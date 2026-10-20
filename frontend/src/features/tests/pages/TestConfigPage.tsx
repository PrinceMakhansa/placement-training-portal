import { useState, type FormEvent, type ReactNode } from "react";
import { Link, useNavigate } from "react-router-dom";
import {
  ArrowLeft,
  ArrowRight,
  Minus,
  Plus,
  ShieldWarning,
  SpinnerGap,
  WarningCircle,
} from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { toApiError } from "@/shared/api/errors";
import {
  ALL_TOPICS,
  TOPIC_LABEL,
  topicPastelClasses,
  type Topic,
} from "@/shared/lib/topics";
import { cn } from "@/shared/lib/utils";
import { createTest } from "../api";
import {
  TEST_CONFIG_BOUNDS,
  type TestDifficulty,
  type TestMode,
  type TestQuestionType,
} from "../types";

const DIFFICULTIES: { value: TestDifficulty | null; label: string }[] = [
  { value: null, label: "Any" },
  { value: "easy", label: "Easy" },
  { value: "medium", label: "Medium" },
  { value: "hard", label: "Hard" },
];

const QUESTION_TYPES: {
  value: TestQuestionType;
  label: string;
  hint: string;
}[] = [
  {
    value: "mcq",
    label: "Multiple choice",
    hint: "One correct option per question.",
  },
  {
    value: "coding",
    label: "Coding",
    hint: "Write a solution scored against test cases.",
  },
];

const MODES: { value: TestMode; label: string; hint: string }[] = [
  {
    value: "normal",
    label: "Normal",
    hint: "Move freely. Tab switches are not logged.",
  },
  {
    value: "strict",
    label: "Strict",
    hint: "Fullscreen enforced. Every violation is logged.",
  },
];

function clamp(value: number, min: number, max: number) {
  return Math.min(max, Math.max(min, value));
}

function ConfigSection({
  index,
  title,
  hint,
  children,
}: {
  index: string;
  title: string;
  hint?: string;
  children: ReactNode;
}) {
  return (
    <section className="border-t border-border px-6 py-6 first:border-t-0 sm:px-8">
      <div className="mb-4 flex flex-wrap items-baseline justify-between gap-x-6 gap-y-1">
        <div>
          <p className="font-mono text-[11px] uppercase tracking-[0.12em] text-muted-foreground">
            {index}
          </p>
          <h2 className="mt-1 font-serif text-lg text-foreground">{title}</h2>
        </div>
        {hint && (
          <p className="text-xs text-muted-foreground">{hint}</p>
        )}
      </div>
      {children}
    </section>
  );
}

function SummaryRow({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex items-baseline justify-between gap-3 border-t border-border/70 pt-3 first:border-t-0 first:pt-0">
      <dt className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
        {label}
      </dt>
      <dd className="text-right text-xs text-foreground">{children}</dd>
    </div>
  );
}

function extractAvailableCount(message: string): number | null {
  const match = message.match(/only\s+(\d+)/i) ?? message.match(/(\d+)/);
  if (!match) return null;
  const parsed = Number(match[1]);
  return Number.isFinite(parsed) ? parsed : null;
}

export function TestConfigPage() {
  const navigate = useNavigate();
  const token = useSessionStore((state) => state.token);
  const openModal = useSessionStore((state) => state.openModal);

  const [topics, setTopics] = useState<Topic[]>([]);
  const [questionType, setQuestionType] = useState<TestQuestionType>("mcq");
  const [difficulty, setDifficulty] = useState<TestDifficulty | null>(null);
  const [questionCountInput, setQuestionCountInput] = useState("10");
  const questionCount = questionCountInput === "" ? Number.NaN : Number(questionCountInput);
  const [timeLimitMinutes, setTimeLimitMinutes] = useState(30);
  const [mode, setMode] = useState<TestMode>("normal");

  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [availableCount, setAvailableCount] = useState<number | null>(null);

  const { minQuestions, maxQuestions, minMinutes, maxMinutes } = TEST_CONFIG_BOUNDS;

  function resetFeedback() {
    setSubmitError(null);
    setAvailableCount(null);
  }

  function toggleTopic(topic: Topic) {
    resetFeedback();
    setTopics((current) =>
      current.includes(topic)
        ? current.filter((t) => t !== topic)
        : [...current, topic],
    );
  }

  function adjustQuestionCount(delta: number) {
    const base = Number.isInteger(questionCount) ? questionCount : minQuestions;
    setQuestionCountInput(String(clamp(base + delta, minQuestions, maxQuestions)));
    resetFeedback();
  }

  function validate(): string | null {
    if (topics.length === 0) {
      return "Pick at least one topic to build the test from.";
    }
    if (
      !Number.isInteger(questionCount) ||
      questionCount < minQuestions ||
      questionCount > maxQuestions
    ) {
      return `Question count must be a whole number between ${minQuestions} and ${maxQuestions}.`;
    }
    if (timeLimitMinutes < minMinutes || timeLimitMinutes > maxMinutes) {
      return `Time limit must be between ${minMinutes} and ${maxMinutes} minutes.`;
    }
    return null;
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    resetFeedback();

    if (!token) {
      setSubmitError("Set a nickname before starting a test.");
      openModal();
      return;
    }

    const validationError = validate();
    if (validationError) {
      setSubmitError(validationError);
      return;
    }

    setIsSubmitting(true);

    try {
      const test = await createTest({
        topics,
        type: questionType,
        difficulty,
        questionCount,
        timeLimitMinutes,
        mode,
      });

      navigate(`/tests/${test.id}/run`);
    } catch (err: unknown) {
      const apiError = toApiError(err);

      if (apiError.code === "INSUFFICIENT_QUESTIONS") {
        const available = extractAvailableCount(apiError.message);
        setAvailableCount(available);
        setSubmitError(apiError.message);
      } else if (apiError.status === 401) {
        setSubmitError("Your session expired. Set a nickname to continue.");
        openModal();
      } else {
        setSubmitError(apiError.message || "Could not create the test. Try again.");
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  const canUseSmallerCount = availableCount !== null && availableCount >= minQuestions;

  return (
    <AppShell className="max-w-[1120px] py-10">
      <div className="mb-8 space-y-4">
        <Button
          variant="ghost"
          size="sm"
          asChild
          className="-ml-2.5 gap-1.5 text-muted-foreground hover:text-foreground"
        >
          <Link to="/questions">
            <ArrowLeft weight="bold" className="size-4" />
            <span>Practice</span>
          </Link>
        </Button>

        <div className="space-y-2">
          <p className="font-mono text-xs uppercase tracking-[0.14em] text-muted-foreground">
            New test · Configuration
          </p>
          <h1 className="font-serif text-3xl font-normal tracking-tight text-foreground md:text-4xl">
            Build a test
          </h1>
          <p className="max-w-2xl text-sm text-muted-foreground md:text-base">
            Choose the shape of the paper. Questions are drawn at random from the
            approved bank and frozen the moment the test starts.
          </p>
        </div>
      </div>

      <form onSubmit={handleSubmit}>
        <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_320px] lg:items-start">
          <div className="overflow-hidden rounded-xl border border-border bg-card">
            <ConfigSection
              index="01 · Topics"
              title="What should it cover?"
              hint={`${topics.length} of ${ALL_TOPICS.length} selected`}
            >
              <div className="flex flex-wrap gap-2" role="group" aria-label="Topics">
                {ALL_TOPICS.map((topic) => {
                  const isSelected = topics.includes(topic);
                  const pastel = topicPastelClasses(topic);

                  return (
                    <button
                      key={topic}
                      type="button"
                      aria-pressed={isSelected}
                      onClick={() => toggleTopic(topic)}
                      className={cn(
                        "rounded-full border px-3 py-1.5 font-mono text-[11px] uppercase tracking-[0.08em] transition-colors active:scale-[0.98]",
                        isSelected
                          ? cn(pastel.bg, pastel.fg, "border-transparent")
                          : "border-border text-muted-foreground hover:border-foreground/30 hover:text-foreground",
                      )}
                    >
                      {TOPIC_LABEL[topic]}
                    </button>
                  );
                })}
              </div>
            </ConfigSection>

            <ConfigSection index="02 · Question type" title="How do you want to answer?">
              <div
                className="grid gap-3 sm:grid-cols-2"
                role="radiogroup"
                aria-label="Question type"
              >
                {QUESTION_TYPES.map((option) => {
                  const isSelected = questionType === option.value;

                  return (
                    <button
                      key={option.value}
                      type="button"
                      role="radio"
                      aria-checked={isSelected}
                      onClick={() => {
                        resetFeedback();
                        setQuestionType(option.value);
                      }}
                      className={cn(
                        "rounded-lg border p-4 text-left transition-colors",
                        isSelected
                          ? "border-foreground bg-muted/40"
                          : "border-border hover:border-foreground/30",
                      )}
                    >
                      <span className="block text-sm font-medium text-foreground">
                        {option.label}
                      </span>
                      <span className="mt-0.5 block text-xs text-muted-foreground">
                        {option.hint}
                      </span>
                    </button>
                  );
                })}
              </div>
            </ConfigSection>

            <ConfigSection index="03 · Difficulty" title="How hard?">
              <div
                className="inline-flex flex-wrap gap-1.5"
                role="radiogroup"
                aria-label="Difficulty"
              >
                {DIFFICULTIES.map((option) => {
                  const isSelected = difficulty === option.value;

                  return (
                    <button
                      key={option.label}
                      type="button"
                      role="radio"
                      aria-checked={isSelected}
                      onClick={() => {
                        resetFeedback();
                        setDifficulty(option.value);
                      }}
                      className={cn(
                        "h-8 rounded-md border px-3.5 text-xs font-medium transition-colors",
                        isSelected
                          ? "border-foreground bg-foreground text-background"
                          : "border-border bg-background text-muted-foreground hover:border-foreground/30 hover:text-foreground",
                      )}
                    >
                      {option.label}
                    </button>
                  );
                })}
              </div>
            </ConfigSection>

            <ConfigSection index="04 · Length" title="How long is the paper?">
              <div className="grid gap-6 sm:grid-cols-2">
                <div>
                  <label
                    htmlFor="question-count"
                    className="mb-2 block font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground"
                  >
                    Questions
                  </label>
                  <div className="flex items-center gap-2">
                    <Button
                      type="button"
                      variant="outline"
                      size="icon"
                      aria-label="Fewer questions"
                      disabled={questionCount <= minQuestions}
                      onClick={() => adjustQuestionCount(-5)}
                    >
                      <Minus weight="bold" className="size-4" />
                    </Button>
                    <Input
                      id="question-count"
                      type="number"
                      inputMode="numeric"
                      step={1}
                      min={minQuestions}
                      max={maxQuestions}
                      value={questionCountInput}
                      onChange={(event) => {
                        setQuestionCountInput(
                          event.target.value.replace(/\D/g, "").slice(0, 3),
                        );
                        resetFeedback();
                      }}
                      onBlur={() => {
                        const parsed = Number.parseInt(questionCountInput, 10);
                        setQuestionCountInput(
                          String(
                            Number.isFinite(parsed)
                              ? clamp(parsed, minQuestions, maxQuestions)
                              : minQuestions,
                          ),
                        );
                      }}
                      className="text-center font-mono"
                    />
                    <Button
                      type="button"
                      variant="outline"
                      size="icon"
                      aria-label="More questions"
                      disabled={questionCount >= maxQuestions}
                      onClick={() => adjustQuestionCount(5)}
                    >
                      <Plus weight="bold" className="size-4" />
                    </Button>
                  </div>
                  <p className="mt-2 text-xs text-muted-foreground">
                    {minQuestions}–{maxQuestions} questions.
                  </p>
                </div>

                <div>
                  <div className="mb-2 flex items-baseline justify-between gap-3">
                    <label
                      htmlFor="time-limit"
                      className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground"
                    >
                      Time limit
                    </label>
                    <span className="font-mono text-xs text-foreground">
                      {timeLimitMinutes} min
                    </span>
                  </div>
                  <input
                    id="time-limit"
                    type="range"
                    min={minMinutes}
                    max={maxMinutes}
                    step={5}
                    value={timeLimitMinutes}
                    onChange={(event) => {
                      setTimeLimitMinutes(Number(event.target.value));
                      resetFeedback();
                    }}
                    className="h-1.5 w-full cursor-pointer appearance-none rounded-full bg-border accent-foreground"
                  />
                  <p className="mt-2 text-xs text-muted-foreground">
                    A server-side timer starts when you begin.
                  </p>
                </div>
              </div>
            </ConfigSection>

            <ConfigSection index="05 · Mode" title="How focused should it be?">
              <div
                className="grid gap-3 sm:grid-cols-2"
                role="radiogroup"
                aria-label="Test mode"
              >
                {MODES.map((option) => {
                  const isSelected = mode === option.value;

                  return (
                    <button
                      key={option.value}
                      type="button"
                      role="radio"
                      aria-checked={isSelected}
                      onClick={() => {
                        resetFeedback();
                        setMode(option.value);
                      }}
                      className={cn(
                        "rounded-lg border p-4 text-left transition-colors",
                        isSelected
                          ? "border-foreground bg-muted/40"
                          : "border-border hover:border-foreground/30",
                      )}
                    >
                      <span className="block text-sm font-medium text-foreground">
                        {option.label}
                      </span>
                      <span className="mt-0.5 block text-xs text-muted-foreground">
                        {option.hint}
                      </span>
                    </button>
                  );
                })}
              </div>

              {mode === "strict" && (
                <div className="mt-3 flex items-start gap-2.5 rounded-lg border border-danger/20 bg-danger-bg p-3 text-danger">
                  <ShieldWarning weight="bold" className="mt-0.5 size-4 shrink-0" aria-hidden />
                  <p className="text-xs leading-relaxed">
                    Strict mode enforces fullscreen and logs tab switches, copy/paste
                    and context-menu attempts. Three violations flag the attempt and
                    exclude it from the leaderboard.
                  </p>
                </div>
              )}
            </ConfigSection>
          </div>

          <aside className="space-y-4 lg:sticky lg:top-[92px]">
            <div className="rounded-xl border border-border bg-card p-6">
              <p className="font-mono text-[11px] uppercase tracking-[0.12em] text-muted-foreground">
                At a glance
              </p>

              <dl className="mt-4 space-y-3">
                <SummaryRow label="Topics">
                  {topics.length === 0 ? (
                    <span className="text-muted-foreground">None yet</span>
                  ) : (
                    <span className="inline-flex flex-wrap justify-end gap-1">
                      {topics.map((topic) => (
                        <span
                          key={topic}
                          className={cn(
                            "rounded-full px-2 py-0.5 font-mono text-[10px] uppercase tracking-[0.06em]",
                            topicPastelClasses(topic).bg,
                            topicPastelClasses(topic).fg,
                          )}
                        >
                          {TOPIC_LABEL[topic]}
                        </span>
                      ))}
                    </span>
                  )}
                </SummaryRow>
                <SummaryRow label="Type">
                  {questionType === "mcq" ? "Multiple choice" : "Coding"}
                </SummaryRow>
                <SummaryRow label="Difficulty">
                  {difficulty ? DIFFICULTIES.find((d) => d.value === difficulty)?.label : "Any"}
                </SummaryRow>
                <SummaryRow label="Questions">
                  {Number.isInteger(questionCount) ? questionCount : "—"}
                </SummaryRow>
                <SummaryRow label="Time">{timeLimitMinutes} min</SummaryRow>
                <SummaryRow label="Mode">
                  <span
                    className={cn(
                      "font-mono text-[11px] uppercase tracking-[0.06em]",
                      mode === "strict" ? "text-danger" : "text-foreground",
                    )}
                  >
                    {mode}
                  </span>
                </SummaryRow>
              </dl>

              {submitError && (
                <div className="mt-4 rounded-lg border border-danger/20 bg-danger-bg p-3 text-danger">
                  <p className="flex items-start gap-2 text-xs leading-relaxed">
                    <WarningCircle weight="bold" className="mt-0.5 size-4 shrink-0" aria-hidden />
                    <span>{submitError}</span>
                  </p>
                  {canUseSmallerCount && (
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      className="mt-2.5 w-full border-danger/30 bg-transparent text-danger hover:bg-danger/10 hover:text-danger"
                      onClick={() => {
                        setQuestionCountInput(String(availableCount));
                        resetFeedback();
                      }}
                    >
                      Start with {availableCount} questions
                    </Button>
                  )}
                </div>
              )}

              <Button
                type="submit"
                disabled={isSubmitting || topics.length === 0}
                className="mt-5 w-full gap-2"
              >
                {isSubmitting ? (
                  <>
                    <SpinnerGap weight="bold" className="size-4 animate-spin" />
                    Building test
                  </>
                ) : (
                  <>
                    Create &amp; start
                    <ArrowRight weight="bold" className="size-4" />
                  </>
                )}
              </Button>

              <p className="mt-3 text-center text-[11px] leading-relaxed text-muted-foreground">
                The selection is frozen when the test starts — it will not change
                on reload.
              </p>
            </div>
          </aside>
        </div>
      </form>
    </AppShell>
  );
}
