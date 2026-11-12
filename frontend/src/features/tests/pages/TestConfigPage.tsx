import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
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
          <p className="font-mono text-[11px] text-muted-foreground">
            {index}
          </p>
          <h2 className="mt-1 font-serif text-[24px] leading-tight text-foreground">{title}</h2>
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
      <dt className="font-mono text-[11px] text-muted-foreground">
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
  const [searchParams] = useSearchParams();
  const token = useSessionStore((state) => state.token);
  const status = useSessionStore((state) => state.status);
  const user = useSessionStore((state) => state.user);
  const openAuthDialog = useSessionStore((state) => state.openAuthDialog);

  const [topics, setTopics] = useState<Topic[]>([]);
  const [questionType, setQuestionType] = useState<TestQuestionType>("mcq");
  const [difficulty, setDifficulty] = useState<TestDifficulty | null>(null);
  const [questionCountInput, setQuestionCountInput] = useState("10");
  const questionCount = questionCountInput === "" ? Number.NaN : Number(questionCountInput);
  const [timeLimitMinutes, setTimeLimitMinutes] = useState(30);
  const [mode, setMode] = useState<TestMode>("normal");
  const [strictAcknowledged, setStrictAcknowledged] = useState(false);

  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [availableCount, setAvailableCount] = useState<number | null>(null);

  useEffect(() => {
    const topicsParam = searchParams.get("topics") ?? searchParams.get("topic");
    if (topicsParam) {
      const parsed = topicsParam
        .split(",")
        .map((topic) => topic.trim())
        .filter((topic): topic is Topic => (ALL_TOPICS as readonly string[]).includes(topic));
      if (parsed.length > 0) {
        setTopics([...new Set(parsed)]);
      }
    }

    const typeParam = searchParams.get("type");
    if (typeParam === "mcq" || typeParam === "coding") {
      setQuestionType(typeParam);
    }

    const difficultyParam = searchParams.get("difficulty");
    if (difficultyParam === "easy" || difficultyParam === "medium" || difficultyParam === "hard") {
      setDifficulty(difficultyParam);
    }
  }, [searchParams]);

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
      setSubmitError("Choose a guest nickname or sign in before starting a test.");
      openAuthDialog("guest");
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
        setSubmitError("Your session expired. Choose a nickname to continue.");
        openAuthDialog("guest");
      } else {
        setSubmitError(apiError.message || "Could not create the test. Try again.");
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  const canUseSmallerCount = availableCount !== null && availableCount >= minQuestions;

  return (
    <AppShell className="max-w-[1200px] py-14">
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

        <div className="border-t border-foreground pt-5">
          <p className="font-mono text-[13px] text-primary">
            New test · Configuration
          </p>
          <h1 className="mt-3 font-serif text-[clamp(44px,5.6vw,68px)] font-normal leading-[1.02] tracking-[-0.025em] text-foreground">
            Build a test
          </h1>
          <p className="mt-4 max-w-[62ch] text-[16.5px] leading-[1.6] text-body">
            Choose the shape of the paper. Questions are drawn at random from the
            approved bank and frozen the moment the test starts.
          </p>
          {status === "anonymous" && (
            <div className="mt-4 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-primary/25 bg-primary/5 p-4 text-sm text-foreground">
              <div>
                <span className="font-semibold text-primary">Identity required:</span>
                <span className="ml-1 text-muted-foreground">Jump in with a disposable guest nickname or sign in with your account.</span>
              </div>
              <div className="flex gap-2">
                <Button size="sm" type="button" onClick={() => openAuthDialog("guest")}>Quick Guest</Button>
                <Button size="sm" variant="outline" type="button" onClick={() => openAuthDialog("login")}>Sign In</Button>
              </div>
            </div>
          )}
          {status === "guest" && user && (
            <div className="mt-4 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-border bg-muted/40 p-3 text-xs text-muted-foreground">
              <span>
                Configuring test as guest <strong className="text-foreground">{user.nickname}</strong> (tab-only session).
              </span>
              <Button size="sm" variant="outline" type="button" onClick={() => openAuthDialog("register")}>
                Save to Permanent Account
              </Button>
            </div>
          )}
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

                  return (
                    <button
                      key={topic}
                      type="button"
                      aria-pressed={isSelected}
                      onClick={() => toggleTopic(topic)}
                      className={cn(
                        "rounded-full border px-3 py-1.5 font-mono text-[11px] transition-colors active:scale-[0.98]",
                        isSelected
                          ? "border-primary bg-primary/8 text-primary"
                          : "border-border text-muted-foreground hover:border-primary/30 hover:text-foreground",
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
                          ? "border-primary bg-primary/8"
                          : "border-border hover:border-primary/30",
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
                          ? "border-primary bg-primary text-primary-foreground"
                          : "border-border bg-transparent text-muted-foreground hover:border-primary/30 hover:text-foreground",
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
                    className="mb-2 block font-mono text-[11px] text-muted-foreground"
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
                      className="font-mono text-[11px] text-muted-foreground"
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
                    className="h-1.5 w-full cursor-pointer appearance-none rounded-full bg-border accent-primary"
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
                        setStrictAcknowledged(false);
                      }}
                      className={cn(
                        "rounded-lg border p-4 text-left transition-colors",
                        isSelected
                          ? "border-primary bg-primary/8"
                          : "border-border hover:border-primary/30",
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
                <div className="mt-3 rounded-lg border border-danger/20 bg-danger-bg p-3 text-danger">
                  <div className="flex items-start gap-2.5">
                    <ShieldWarning weight="bold" className="mt-0.5 size-4 shrink-0" aria-hidden />
                    <div className="text-xs leading-relaxed">
                      <p className="font-semibold">Strict mode notice</p>
                      <p className="mt-1">
                        Fullscreen is requested and tab switches, copy/paste and context-menu attempts are logged. Three violations flag the attempt and exclude it from the leaderboard.
                      </p>
                      <p className="mt-1">
                        On phones and tablets, fullscreen and tab detection are less reliable. Use strict mode on a desktop browser if you want this enforced as intended.
                      </p>
                    </div>
                  </div>
                  <label className="mt-3 flex cursor-pointer items-start gap-2 border-t border-danger/20 pt-3 text-xs font-medium">
                    <input
                      type="checkbox"
                      checked={strictAcknowledged}
                      onChange={(event) => setStrictAcknowledged(event.target.checked)}
                      className="mt-0.5 size-4 accent-[var(--danger)]"
                    />
                    I understand that strict mode logs my activity and that 3 violations will flag my attempt.
                  </label>
                </div>
              )}
            </ConfigSection>
          </div>

          <aside className="space-y-4 lg:sticky lg:top-[92px]">
            <div className="rounded-xl border border-border bg-card p-6">
              <p className="font-mono text-[11px] text-muted-foreground">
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
                          className="rounded-md bg-primary/8 px-2 py-0.5 font-mono text-[10px] text-primary"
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
                      "font-mono text-[11px]",
                      mode === "strict" ? "text-danger" : "text-foreground",
                    )}
                  >
                    {mode}
                  </span>
                </SummaryRow>
              </dl>

              {submitError && (
                <div className="mt-4 rounded-lg border border-danger/25 bg-danger-bg p-3 text-danger">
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
                disabled={isSubmitting || topics.length === 0 || (mode === "strict" && !strictAcknowledged)}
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
