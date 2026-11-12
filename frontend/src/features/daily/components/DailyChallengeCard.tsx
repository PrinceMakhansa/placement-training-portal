import { useEffect, useState } from "react";
import {
  ArrowRight,
  CheckCircle,
  Fire,
  SpinnerGap,
  WarningCircle,
  XCircle,
} from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";
import { Button } from "@/shared/ui/button";
import { toApiError } from "@/shared/api/errors";
import { TOPIC_LABEL, type Topic } from "@/shared/lib/topics";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { answerDailyChallenge, fetchDailyChallenge } from "../api";
import type { DailyChallenge } from "../types";

function formatDay(value: string) {
  const date = new Date(`${value}T00:00:00`);
  return date.toLocaleDateString(undefined, {
    weekday: "long",
    month: "long",
    day: "numeric",
  });
}

export function DailyChallengeCard({ compact = false }: { compact?: boolean }) {
  const token = useSessionStore((state) => state.token);
  const openModal = useSessionStore((state) => state.openModal);
  const setStreak = useSessionStore((state) => state.setStreak);

  const [challenge, setChallenge] = useState<DailyChallenge | null>(null);
  const [selected, setSelected] = useState<number | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!token) {
      setChallenge(null);
      return;
    }

    let cancelled = false;
    setIsLoading(true);

    fetchDailyChallenge()
      .then((data) => {
        if (cancelled) return;
        setChallenge(data);
        setSelected(data.selectedOptionIndex ?? null);
        setStreak(data.currentStreak);
        setError(null);
      })
      .catch((err: unknown) => {
        if (!cancelled) setError(toApiError(err).message);
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [token, setStreak]);

  async function handleAnswer() {
    if (selected === null || isSubmitting) return;
    setIsSubmitting(true);
    setError(null);

    try {
      const result = await answerDailyChallenge(selected);
      setStreak(result.currentStreak);
      setChallenge((current) =>
        current
          ? {
              ...current,
              completedToday: true,
              wasCorrect: result.wasCorrect,
              selectedOptionIndex: selected,
              correctOptionIndex: result.correctOptionIndex,
              explanation: result.explanation,
              currentStreak: result.currentStreak,
            }
          : current,
      );
    } catch (err: unknown) {
      const apiError = toApiError(err);
      if (apiError.status === 409) {
        try {
          const fresh = await fetchDailyChallenge();
          setChallenge(fresh);
          setSelected(fresh.selectedOptionIndex ?? selected);
          setStreak(fresh.currentStreak);
        } catch {
          setError("You already answered today — reload to see the result.");
        }
      } else {
        setError(apiError.message);
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  if (!token) {
    return (
      <div className="rounded-xl border border-border bg-card p-6 sm:p-8">
        <p className="font-mono text-[10px] uppercase tracking-[0.12em] text-warning">
          Daily challenge
        </p>
        <h2 className="mt-2 font-serif text-xl text-foreground">One question a day</h2>
        <p className="mt-2 max-w-md text-sm leading-relaxed text-muted-foreground">
          Pick a nickname and today's question is yours to answer. A wrong answer still keeps the
          participation streak alive.
        </p>
        <Button className="mt-5" onClick={openModal}>
          Choose a nickname
          <ArrowRight weight="bold" />
        </Button>
      </div>
    );
  }

  if (isLoading) {
    return (
      <div className="flex min-h-[180px] items-center justify-center rounded-xl border border-border bg-card">
        <SpinnerGap weight="bold" className="size-6 animate-spin text-muted-foreground" />
      </div>
    );
  }

  if (error && !challenge) {
    return (
      <div className="rounded-xl border border-danger/25 bg-danger-bg p-6">
        <p className="flex items-center gap-2 font-mono text-[10px] uppercase tracking-[0.1em] text-danger">
          <WarningCircle weight="bold" className="size-4" />
          Daily challenge unavailable
        </p>
        <p className="mt-2 text-sm text-danger">{error}</p>
      </div>
    );
  }

  if (!challenge) {
    return null;
  }

  const { question, completedToday } = challenge;
  const answered = completedToday;
  const wasCorrect = challenge.wasCorrect === true;

  return (
    <div className={cn(
      "overflow-hidden rounded-2xl border bg-card shadow-hover",
      compact ? "border-border" : "border-warning/25",
    )}>
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-border bg-warning-bg/20 px-6 py-5 sm:px-8">
        <div className="flex items-center gap-2">
          <span className="flex size-6 items-center justify-center rounded-md bg-warning-bg text-warning">
            <Fire weight="bold" className="size-3.5" />
          </span>
          <span className="font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground">
            {formatDay(challenge.date)}
          </span>
        </div>
        <div className="flex items-center gap-3">
          <span className="rounded-full bg-warning-bg px-2 py-0.5 font-mono text-[10px] uppercase tracking-[0.08em] text-warning">
            {challenge.currentStreak} day streak
          </span>
          {!compact && (
            <span className="rounded-full bg-muted/60 px-2 py-0.5 font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
              {TOPIC_LABEL[question.topic as Topic] ?? question.topic}
            </span>
          )}
        </div>
      </div>

      <div className={cn(
        "px-6 sm:px-8",
        compact ? "py-5 sm:py-6" : "py-7 sm:py-8",
      )}>
        <h2 className="font-serif text-2xl leading-[1.12] text-foreground sm:text-3xl">
          {question.title}
        </h2>
        {!question.title.trim().toLowerCase().includes(question.statement.trim().toLowerCase()) && (
          <p className="mt-3 text-base leading-relaxed text-muted-foreground">{question.statement}</p>
        )}

        <div className="mt-6 space-y-3">
          {question.options.map((option, index) => {
            const isSelected = (answered ? challenge.selectedOptionIndex : selected) === index;
            const isCorrect = answered && challenge.correctOptionIndex === index;

            return (
              <button
                key={index}
                type="button"
                disabled={answered || isSubmitting}
                onClick={() => setSelected(index)}
                className={cn(
                  "flex w-full items-start gap-3 rounded-lg border px-4 py-4 text-left text-[15px] transition-colors",
                  "disabled:cursor-default focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/40",
                  isCorrect && "border-success/30 bg-success-bg",
                  isSelected && !isCorrect && answered && "border-danger/30 bg-danger-bg",
                  isSelected && !answered && "border-foreground/30 bg-muted/40",
                  !isSelected && !isCorrect && "border-border bg-card hover:border-foreground/20",
                )}
              >
                <span className="mt-0.5 font-mono text-xs uppercase text-muted-foreground">
                  {String.fromCharCode(65 + index)}
                </span>
                <span className="flex-1 text-foreground">{option}</span>
                {isCorrect && (
                  <CheckCircle weight="bold" className="mt-0.5 size-4 text-success" />
                )}
                {isSelected && !isCorrect && answered && (
                  <XCircle weight="bold" className="mt-0.5 size-4 text-danger" />
                )}
              </button>
            );
          })}
        </div>

        {answered ? (
          <div className="mt-4 space-y-3">
            <p
              className={cn(
                "flex items-center gap-2 font-mono text-[11px] uppercase tracking-[0.1em]",
                wasCorrect ? "text-success" : "text-danger",
              )}
            >
              {wasCorrect ? (
                <CheckCircle weight="bold" className="size-4" />
              ) : (
                <XCircle weight="bold" className="size-4" />
              )}
              {wasCorrect ? "Correct — streak kept" : "Wrong this time, but the streak still counts"}
            </p>
            {challenge.explanation && (
              <div className="rounded-lg border border-border bg-muted/20 px-3 py-2.5">
                <p className="font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground">
                  Explanation
                </p>
                <p className="mt-1 text-sm leading-relaxed text-foreground">
                  {challenge.explanation}
                </p>
              </div>
            )}

          </div>
        ) : (
          <div className="mt-4 flex flex-wrap items-center justify-between gap-3 border-t border-border pt-4">
            <p className="font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
              {selected === null ? "Pick an option to answer" : "Ready when you are"}
            </p>
            <Button onClick={handleAnswer} disabled={selected === null || isSubmitting}>
              {isSubmitting ? (
                <>
                  <SpinnerGap weight="bold" className="animate-spin" />
                  Submitting
                </>
              ) : (
                <>
                  Lock in answer
                  <ArrowRight weight="bold" />
                </>
              )}
            </Button>
          </div>
        )}

        {error && <p className="mt-3 text-xs text-danger">{error}</p>}
      </div>
    </div>
  );
}
