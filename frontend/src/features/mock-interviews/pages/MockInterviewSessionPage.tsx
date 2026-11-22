import { useEffect, useMemo, useRef, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { CaretLeft, CaretRight, CheckCircle, SpinnerGap } from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { cn } from "@/shared/lib/utils";
import { toApiError } from "@/shared/api/errors";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { AuthRequiredGate } from "@/features/session/components/AuthRequiredGate";
import {
  completeMockInterview,
  fetchMockInterview,
  saveMockInterviewAnswer,
} from "../api";
import type { ChecklistSelfScore, MockInterviewDetail } from "../types";

type Draft = {
  responseNotes: string;
  checklist: number[];
  selfRating: number | null;
};

function formatTimer(totalSeconds: number) {
  const minutes = Math.floor(totalSeconds / 60).toString().padStart(2, "0");
  const seconds = (totalSeconds % 60).toString().padStart(2, "0");
  return `${minutes}:${seconds}`;
}

function buildDraft(detail: MockInterviewDetail, index: number): Draft {
  const prompt = detail.questions[index];
  const saved = detail.answers.find((answer) => answer.questionId === prompt.questionId);
  const scoresByPoint = new Map<string, number>(
    (saved?.checklistSelfScores ?? []).map((score) => [score.point, score.score])
  );

  return {
    responseNotes: saved?.responseNotes ?? "",
    checklist: prompt.expectedPoints.map((point) => scoresByPoint.get(point) ?? 3),
    selfRating: saved?.selfRating ?? null,
  };
}

export function MockInterviewSessionPage() {
  const { id } = useParams();
  const sessionId = Number(id);
  const token = useSessionStore((state) => state.token);

  const [detail, setDetail] = useState<MockInterviewDetail | null>(null);
  const [drafts, setDrafts] = useState<Record<number, Draft>>({});
  const [currentIndex, setCurrentIndex] = useState(0);
  const [elapsedSeconds, setElapsedSeconds] = useState(0);
  const [dirtyKey, setDirtyKey] = useState(0);
  const [saveState, setSaveState] = useState<"idle" | "saving" | "saved" | "error">("idle");
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isCompleting, setIsCompleting] = useState(false);
  const [totalSelfScore, setTotalSelfScore] = useState<number | null>(null);
  const [ratedCount, setRatedCount] = useState<number | null>(null);
  const currentDraftRef = useRef<Draft | null>(null);
  const elapsedRef = useRef(0);

  useEffect(() => {
    if (!token || !Number.isFinite(sessionId)) return;
    let cancelled = false;
    setIsLoading(true);

    fetchMockInterview(sessionId)
      .then((result) => {
        if (cancelled) return;
        setDetail(result);
        setDrafts(
          Object.fromEntries(
            result.questions.map((_, index) => [index, buildDraft(result, index)])
          )
        );
        if (result.totalSelfScore !== null || result.completedAt) {
          setTotalSelfScore(result.totalSelfScore);
        }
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
  }, [token, sessionId]);

  const isComplete = Boolean(detail?.completedAt) || ratedCount !== null;

  useEffect(() => {
    if (!detail || isComplete) return;
    setElapsedSeconds(0);
    const timer = window.setInterval(() => setElapsedSeconds((value) => value + 1), 1000);
    return () => window.clearInterval(timer);
  }, [currentIndex, detail, isComplete]);

  const draft = detail ? drafts[currentIndex] : undefined;
  const prompt = detail?.questions[currentIndex];

  useEffect(() => {
    currentDraftRef.current = draft ?? null;
  }, [draft]);

  useEffect(() => {
    elapsedRef.current = elapsedSeconds;
  }, [elapsedSeconds]);

  useEffect(() => {
    if (!detail || !prompt || !draft || dirtyKey === 0 || isComplete) return;
    let cancelled = false;
    setSaveState("saving");

    const checklist: ChecklistSelfScore[] = prompt.expectedPoints.map((point, index) => ({
      point,
      score: draft.checklist[index] ?? 3,
    }));

    const timer = window.setTimeout(() => {
      saveMockInterviewAnswer(sessionId, prompt.questionId, {
        responseNotes: draft.responseNotes.trim() || null,
        checklistSelfScores: checklist,
        selfRating: draft.selfRating,
        durationSeconds: elapsedRef.current,
      })
        .then(() => {
          if (!cancelled) setSaveState("saved");
        })
        .catch((err: unknown) => {
          if (!cancelled) {
            setSaveState("error");
            setError(toApiError(err).message);
          }
        });
    }, 3000);

    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [draft, dirtyKey, detail, prompt, sessionId, isComplete]);

  function updateDraft(patch: Partial<Draft>) {
    setDrafts((current) => ({
      ...current,
      [currentIndex]: { ...(current[currentIndex] ?? buildDraft(detail!, currentIndex)), ...patch },
    }));
    setDirtyKey((key) => key + 1);
  }

  async function handleComplete() {
    if (!detail || !prompt) return;
    setIsCompleting(true);
    setError(null);
    try {
      const checklist: ChecklistSelfScore[] = prompt.expectedPoints.map((point, index) => ({
        point,
        score: (currentDraftRef.current?.checklist[index] ?? 3),
      }));
      await saveMockInterviewAnswer(sessionId, prompt.questionId, {
        responseNotes: currentDraftRef.current?.responseNotes.trim() || null,
        checklistSelfScores: checklist,
        selfRating: currentDraftRef.current?.selfRating ?? null,
        durationSeconds: elapsedRef.current,
      });
      const result = await completeMockInterview(sessionId);
      setTotalSelfScore(result.totalSelfScore);
      setRatedCount(result.ratedCount);
      const refreshed = await fetchMockInterview(sessionId);
      setDetail(refreshed);
    } catch (err: unknown) {
      setError(toApiError(err).message);
    } finally {
      setIsCompleting(false);
    }
  }

  const weakestPoints = useMemo(() => {
    if (!detail || !isComplete) return [];
    return detail.answers
      .flatMap((answer) =>
        (answer.checklistSelfScores ?? [])
          .filter((score) => score.score <= 2)
          .map((score) => ({ title: detail.questions.find((q) => q.questionId === answer.questionId)?.title ?? "Prompt", point: score.point, score: score.score }))
      )
      .slice(0, 5);
  }, [detail, isComplete]);

  if (!token) {
    return (
      <AuthRequiredGate
        title="Pick a nickname to practice"
        description="Choose a guest nickname or sign in to open this mock interview session."
      />
    );
  }

  if (isLoading) {
    return (
      <AppShell className="flex min-h-[60vh] items-center justify-center">
        <SpinnerGap className="size-6 animate-spin text-primary" aria-label="Loading session" />
      </AppShell>
    );
  }

  if (!detail || !prompt || !draft) {
    return (
      <AppShell className="flex min-h-[60vh] flex-col items-center justify-center gap-4 text-center">
        <p className="font-serif text-2xl text-foreground">Session unavailable</p>
        <p className="text-sm text-muted-foreground">{error ?? "This session could not be loaded."}</p>
        <Button asChild variant="outline">
          <Link to="/mock-interviews">Start a new round</Link>
        </Button>
      </AppShell>
    );
  }

  return (
    <AppShell className="max-w-[920px] py-14 space-y-8">
      <div className="border-t border-foreground pt-5">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <p className="font-mono text-[13px] text-primary">
              {isComplete ? "Session summary" : "Mock interview"}
            </p>
            <h1 className="mt-3 font-serif text-3xl font-normal text-foreground">
              {isComplete ? "Round complete" : detail.topics.join(" · ")}
            </h1>
            <p className="mt-2 font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
              {detail.questions.length} prompts
              {isComplete && totalSelfScore !== null ? ` · average ${totalSelfScore.toFixed(2)} / 5` : ""}
            </p>
          </div>
          {!isComplete ? (
            <div className="text-right">
              <p className="font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
                This prompt
              </p>
              <p className="font-mono text-xl text-foreground">{formatTimer(elapsedSeconds)}</p>
              <p className="mt-1 font-mono text-[10px] text-muted-foreground">
                {saveState === "saving"
                  ? "Saving…"
                  : saveState === "error"
                    ? "Save failed"
                    : saveState === "saved"
                      ? "Saved"
                      : "Autosaves every 3s"}
              </p>
            </div>
          ) : null}
        </div>
      </div>

      {error ? <p className="text-sm text-danger">{error}</p> : null}

      {!isComplete ? (
        <>
          <div className="flex items-center gap-1.5" aria-label="Progress">
            {detail.questions.map((item, index) => (
              <button
                key={item.questionId}
                type="button"
                onClick={() => setCurrentIndex(index)}
                aria-label={`Go to prompt ${index + 1}`}
                className={cn(
                  "h-1.5 flex-1 rounded-full transition-colors",
                  index === currentIndex ? "bg-primary" : "bg-border"
                )}
              />
            ))}
          </div>

          <section className="rounded-xl border border-border bg-card p-6 sm:p-8">
            <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
              Prompt {currentIndex + 1} of {detail.questions.length} · {prompt.difficulty}
            </p>
            <h2 className="mt-2 font-serif text-2xl text-foreground">{prompt.title}</h2>
            <p className="mt-4 whitespace-pre-wrap text-[15.5px] leading-[1.6] text-body">
              {prompt.statement}
            </p>

            <div className="mt-8 space-y-2 border-t border-border pt-6">
              <label htmlFor="response-notes" className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
                What you said / would say
              </label>
              <textarea
                id="response-notes"
                rows={5}
                value={draft.responseNotes}
                onChange={(event) => updateDraft({ responseNotes: event.target.value })}
                placeholder="Bullet points are fine…"
                className="w-full rounded-md border border-border bg-background p-3 text-sm focus:outline-none focus:ring-1 focus:ring-primary"
              />
            </div>

            <div className="mt-8 space-y-4 border-t border-border pt-6">
              <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
                Self-evaluation checklist
              </p>
              {prompt.expectedPoints.map((point, pointIndex) => (
                <div key={point} className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
                  <span className="text-sm text-foreground">{point}</span>
                  <div className="flex gap-1">
                    {[1, 2, 3, 4, 5].map((score) => (
                      <button
                        key={score}
                        type="button"
                        onClick={() => {
                          const next = [...draft.checklist];
                          next[pointIndex] = score;
                          updateDraft({ checklist: next });
                        }}
                        aria-label={`${point}: ${score} out of 5`}
                        className={cn(
                          "size-7 rounded-md border font-mono text-[11px] transition-colors",
                          draft.checklist[pointIndex] === score
                            ? "border-primary bg-primary text-primary-foreground"
                            : "border-border text-muted-foreground hover:bg-secondary"
                        )}
                      >
                        {score}
                      </button>
                    ))}
                  </div>
                </div>
              ))}
            </div>

            <div className="mt-8 space-y-3 border-t border-border pt-6">
              <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
                Overall rating for this prompt
              </p>
              <div className="flex flex-wrap gap-2">
                {[1, 2, 3, 4, 5].map((score) => (
                  <button
                    key={score}
                    type="button"
                    onClick={() => updateDraft({ selfRating: score })}
                    className={cn(
                      "rounded-md border px-3 py-1.5 font-mono text-xs transition-colors",
                      draft.selfRating === score
                        ? "border-primary bg-primary text-primary-foreground"
                        : "border-border text-muted-foreground hover:bg-secondary"
                    )}
                  >
                    {score} / 5
                  </button>
                ))}
              </div>
            </div>
          </section>

          <div className="flex flex-wrap items-center justify-between gap-3">
            <Button
              variant="outline"
              disabled={currentIndex === 0}
              onClick={() => setCurrentIndex((index) => index - 1)}
            >
              <CaretLeft /> Previous
            </Button>
            {currentIndex < detail.questions.length - 1 ? (
              <Button onClick={() => setCurrentIndex((index) => index + 1)}>
                Next prompt <CaretRight />
              </Button>
            ) : (
              <Button onClick={handleComplete} disabled={isCompleting}>
                <CheckCircle /> {isCompleting ? "Finishing…" : "Complete round"}
              </Button>
            )}
          </div>
        </>
      ) : (
        <>
          <section className="rounded-xl border border-primary bg-primary/5 p-6 sm:p-8">
            <CheckCircle weight="fill" className="size-7 text-primary" aria-hidden />
            <h2 className="mt-3 font-serif text-2xl text-foreground">
              {totalSelfScore !== null ? `Average ${totalSelfScore.toFixed(2)} / 5` : "Round complete"}
            </h2>
            <p className="mt-2 text-sm text-body">
              {ratedCount ?? 0} of {detail.questions.length} prompts rated. Nothing here is graded — use it to find what to rehearse next.
            </p>
          </section>

          <div className="divide-y divide-border border-y border-border">
            {detail.questions.map((item, index) => {
              const answer = detail.answers.find((candidate) => candidate.questionId === item.questionId);
              return (
                <article key={item.questionId} className="py-5">
                  <div className="flex items-start justify-between gap-4">
                    <div>
                      <p className="font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
                        Prompt {index + 1}
                      </p>
                      <h3 className="mt-1 font-medium text-foreground">{item.title}</h3>
                    </div>
                    <span className="shrink-0 rounded-md border border-border px-2 py-1 font-mono text-[11px] text-primary">
                      {answer?.selfRating !== null && answer?.selfRating !== undefined
                        ? `${answer.selfRating} / 5`
                        : "unrated"}
                    </span>
                  </div>
                  {answer?.responseNotes ? (
                    <p className="mt-3 whitespace-pre-wrap text-sm text-body">{answer.responseNotes}</p>
                  ) : null}
                </article>
              );
            })}
          </div>

          {weakestPoints.length > 0 ? (
            <section className="rounded-xl border border-border bg-card p-6">
              <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
                Worth rehearsing
              </p>
              <ul className="mt-3 space-y-2 text-sm text-body">
                {weakestPoints.map((entry, index) => (
                  <li key={`${entry.title}-${index}`}>
                    <span className="text-foreground">{entry.title}</span>: “{entry.point}” — you rated it {entry.score}/5
                  </li>
                ))}
              </ul>
            </section>
          ) : null}

          <div className="flex flex-wrap gap-3">
            <Button asChild>
              <Link to="/mock-interviews">New round</Link>
            </Button>
            <Button asChild variant="outline">
              <Link to="/me/mock-interviews">My sessions</Link>
            </Button>
          </div>
        </>
      )}
    </AppShell>
  );
}
