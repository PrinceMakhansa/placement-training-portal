import { useEffect, useState, useCallback } from "react";
import { useParams, Link } from "react-router-dom";
import {
  BookmarkSimple,
  CaretLeft,
  CaretRight,
  CheckCircle,
  WarningCircle,
  SpinnerGap,
  ArrowRight,
  Flag,
} from "@phosphor-icons/react";
import { Button } from "@/shared/ui/button";
import { Badge } from "@/shared/ui/badge";
import { toApiError } from "@/shared/api/errors";
import { startTestAttempt, fetchAttemptProgress } from "../runner-api";
import { useTestRunnerStore } from "../runner-store";
import { RunnerHeader } from "../components/RunnerHeader";
import { QuestionPalette } from "../components/QuestionPalette";
import { McqWorkspace } from "../components/McqWorkspace";
import { CodingWorkspace } from "../components/CodingWorkspace";
import { SubmitDialog } from "../components/SubmitDialog";
import { StrictEnforcer } from "../components/StrictEnforcer";
import { ViolationWarningDialog } from "../components/ViolationWarningDialog";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

const ATTEMPT_KEY_PREFIX = "placeprep_attempt_";

function attemptStorageKey(testId: number) {
  return `${ATTEMPT_KEY_PREFIX}${testId}`;
}

function getStoredAttemptId(testId: number): number | null {
  try {
    const raw = window.localStorage.getItem(attemptStorageKey(testId));
    const parsed = raw ? Number.parseInt(raw, 10) : Number.NaN;
    return Number.isFinite(parsed) ? parsed : null;
  } catch {
    return null;
  }
}

function setStoredAttemptId(testId: number, attemptId: number) {
  try {
    window.localStorage.setItem(attemptStorageKey(testId), String(attemptId));
  } catch {
    // Non-critical: a refresh will fall back to a new attempt.
  }
}

function clearStoredAttemptId(testId: number) {
  try {
    window.localStorage.removeItem(attemptStorageKey(testId));
  } catch {
    // Ignore storage failures.
  }
}

export function TestRunnerPage() {
  const { id } = useParams<{ id: string }>();
  const user = useSessionStore((state) => state.user);
  const openAuthDialog = useSessionStore((state) => state.openAuthDialog);
  const testId = id ? parseInt(id, 10) : null;
  const isInvalidId = !testId || isNaN(testId);

  const [isLoading, setIsLoading] = useState(!isInvalidId);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [isSubmitOpen, setIsSubmitOpen] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);

  const {
    questions,
    currentIndex,
    setCurrentIndex,
    markedForReview,
    toggleMarkForReview,
    initFromStart,
    initFromProgress,
    submitTestAttempt,
    submitResult,
  } = useTestRunnerStore();

  const activeQuestion = questions[currentIndex] ?? null;

  // Initialize or resume attempt
  useEffect(() => {
    if (isInvalidId) return;

    let isMounted = true;

    async function loadAttempt() {
      const storedAttemptId = getStoredAttemptId(testId!);

      if (storedAttemptId) {
        try {
          const progressData = await fetchAttemptProgress(storedAttemptId);
          if (isMounted) {
            initFromProgress(progressData);
            setIsLoading(false);
          }
          return;
        } catch {
          clearStoredAttemptId(testId!);
        }
      }

      try {
        const startData = await startTestAttempt(testId!);
        setStoredAttemptId(testId!, startData.attemptId);
        if (isMounted) {
          initFromStart(startData);
          setIsLoading(false);
        }
      } catch (err: unknown) {
        const apiErr = toApiError(err);

        if (apiErr.code === "ATTEMPT_IN_PROGRESS" || apiErr.status === 409) {
          if (isMounted) {
            setLoadError(
              "This test is already in progress in another tab. Return to that tab to keep answering.",
            );
            setIsLoading(false);
          }
          return;
        }

        if (isMounted) {
          setLoadError(apiErr.message || "Could not start the test. Please try again.");
          setIsLoading(false);
        }
      }
    }

    loadAttempt();

    return () => {
      isMounted = false;
    };
  }, [testId, isInvalidId, initFromStart, initFromProgress]);

  const handleTimeUp = useCallback(async () => {
    try {
      await submitTestAttempt(true);
      clearStoredAttemptId(testId!);
    } catch (err: unknown) {
      setSubmitError(toApiError(err).message || "Time is up, but scoring could not be completed. Your answers are saved; please retry.");
    }
  }, [submitTestAttempt, testId]);

  const handleConfirmSubmit = async () => {
    setSubmitError(null);
    try {
      await submitTestAttempt(false);
      clearStoredAttemptId(testId!);
      setIsSubmitOpen(false);
    } catch (err: unknown) {
      const apiErr = toApiError(err);
      setSubmitError(
        apiErr.code === "CODE_EXECUTION_UNAVAILABLE"
          ? "Code execution is temporarily unavailable. Your answers are saved; please retry."
          : apiErr.message || "Submission failed. Your answers are saved; please retry.",
      );
    }
  };

  if (isInvalidId) {
    return (
      <div className="flex h-dvh flex-col items-center justify-center bg-background p-6">
        <div className="mx-auto max-w-md rounded-xl border border-danger/25 bg-danger-bg p-8 text-center text-danger">
          <WarningCircle weight="bold" className="mx-auto size-10" />
          <h2 className="mt-3 font-serif text-lg font-semibold">Invalid Test Identifier</h2>
          <p className="mt-2 text-sm leading-relaxed">The test identifier provided in the URL is invalid.</p>
          <div className="mt-6 flex justify-center gap-3">
            <Button variant="outline" asChild>
              <Link to="/tests/new">Create a test</Link>
            </Button>
          </div>
        </div>
      </div>
    );
  }

  if (isLoading) {
    return (
      <div className="flex h-dvh flex-col items-center justify-center bg-background p-6">
        <SpinnerGap className="size-8 animate-spin text-muted-foreground" />
        <p className="mt-4 font-mono text-sm text-muted-foreground">Preparing your test paper...</p>
      </div>
    );
  }

  if (loadError) {
    return (
      <div className="flex h-dvh flex-col items-center justify-center bg-background p-6">
        <div className="mx-auto max-w-md rounded-xl border border-danger/25 bg-danger-bg p-8 text-center text-danger">
          <WarningCircle weight="bold" className="mx-auto size-10" />
          <h2 className="mt-3 font-serif text-lg font-semibold">Unable to Start Test</h2>
          <p className="mt-2 text-sm leading-relaxed">{loadError}</p>
          <div className="mt-6 flex justify-center gap-3">
            <Button variant="outline" asChild>
              <Link to="/tests/new">Create a new test</Link>
            </Button>
            <Button onClick={() => window.location.reload()}>Retry</Button>
          </div>
        </div>
      </div>
    );
  }

  // Submission Complete View
  if (submitResult) {
    return (
      <div className="flex min-h-dvh flex-col items-center justify-center bg-background p-6">
        <div className="mx-auto max-w-md rounded-xl border border-border bg-card p-8 text-center">
          <CheckCircle weight="fill" className="mx-auto size-12 text-primary" />
          <h2 className="mt-4 font-serif text-2xl text-foreground">Test Completed</h2>
          <p className="mt-2 text-sm text-muted-foreground">
            {submitResult.isAutoSubmitted
              ? "Time expired. Your answers were automatically submitted and graded."
              : "Your test attempt has been submitted and graded successfully."}
          </p>

          {submitResult.isFlagged && (
            <div className="mt-4 flex items-start gap-2 rounded-lg border border-danger/25 bg-danger-bg p-3 text-xs font-semibold text-danger">
              <Flag weight="fill" className="mt-0.5 size-4 shrink-0" aria-hidden />
              <span>Flagged attempt — 3 or more proctoring violations recorded. Result is excluded from public leaderboards.</span>
            </div>
          )}

          <div className="mt-6 rounded-lg border border-border bg-muted/20 p-4">
            <span className="font-mono text-xs tracking-wider text-muted-foreground">
              Final Score
            </span>
            <div className="mt-1 font-mono text-3xl font-bold text-foreground">
              {submitResult.score} <span className="text-sm font-normal text-muted-foreground">/ {submitResult.maxScore}</span>
            </div>
          </div>

          {user?.isGuest && (
            <div className="mt-6 rounded-xl border border-primary/30 bg-primary/5 p-4 text-left">
              <p className="font-semibold text-sm text-foreground">Save your score to a permanent account</p>
              <p className="mt-1 text-xs text-muted-foreground">
                You completed this test as guest <strong className="text-foreground">{user.nickname}</strong>. Create an account to preserve this attempt on your permanent record and appear on the leaderboard!
              </p>
              <Button
                size="sm"
                className="mt-3 w-full"
                onClick={() => openAuthDialog("register")}
              >
                Save to Permanent Account
              </Button>
            </div>
          )}

          <div className="mt-8 flex flex-col gap-3">
            <Button asChild className="gap-2">
              <Link to={`/attempts/${submitResult.attemptId}/results`}>
                Review answers
                <ArrowRight weight="bold" className="size-4" />
              </Link>
            </Button>
            <Button variant="outline" asChild>
              <Link to="/questions">Practice More Questions</Link>
            </Button>
            <Button variant="outline" asChild>
              <Link to="/tests/new">Configure Another Test</Link>
            </Button>
          </div>
        </div>
      </div>
    );
  }

  const isMarked = activeQuestion ? markedForReview.includes(activeQuestion.id) : false;

  return (
    <div className="flex h-dvh flex-col overflow-hidden bg-background">
      {/* Top Runner Header */}
      <RunnerHeader onSubmitClick={() => setIsSubmitOpen(true)} onTimeUp={handleTimeUp} />

      {/* Sub Header: Question Navigation Bar */}
      <div className="flex h-11 shrink-0 items-center justify-between border-b border-border bg-muted/20 px-4 md:px-6">
        <div className="flex items-center gap-3">
          <span className="font-mono text-xs font-semibold text-foreground">
            Question {currentIndex + 1} of {questions.length}
          </span>
          {activeQuestion && (
            <>
              <Badge variant="outline" className="text-[10px]">
                {activeQuestion.type}
              </Badge>
              <Badge variant="secondary" className="text-[10px]">
                {activeQuestion.topic}
              </Badge>
              <span className="hidden font-mono text-xs text-muted-foreground sm:inline">
                Difficulty: {activeQuestion.difficulty}
              </span>
            </>
          )}
        </div>

        <div className="flex items-center gap-2">
          {activeQuestion && (
            <Button
              variant="ghost"
              size="sm"
              onClick={() => toggleMarkForReview(activeQuestion.id)}
              className={`h-7 gap-1 px-2.5 font-mono text-xs ${
                isMarked
                  ? "bg-primary/8 text-primary hover:bg-primary/10"
                  : "text-muted-foreground hover:text-foreground"
              }`}
            >
              <BookmarkSimple weight={isMarked ? "fill" : "bold"} className="size-3.5" />
              <span>{isMarked ? "Marked for review" : "Mark for review"}</span>
            </Button>
          )}

          <div className="h-4 w-px bg-border" />

          <Button
            variant="ghost"
            size="sm"
            onClick={() => setCurrentIndex(currentIndex - 1)}
            disabled={currentIndex === 0}
            className="size-7 p-0"
            aria-label="Previous question"
          >
            <CaretLeft weight="bold" className="size-4" />
          </Button>

          <Button
            variant="ghost"
            size="sm"
            onClick={() => setCurrentIndex(currentIndex + 1)}
            disabled={currentIndex === questions.length - 1}
            className="size-7 p-0"
            aria-label="Next question"
          >
            <CaretRight weight="bold" className="size-4" />
          </Button>
        </div>
      </div>

      {submitError && (
        <div role="alert" className="flex items-center justify-between gap-3 border-b border-warning/30 bg-warning-bg px-4 py-2 text-xs text-warning">
          <span>{submitError}</span>
          <button type="button" onClick={() => setSubmitError(null)} className="font-semibold underline underline-offset-2">
            Dismiss
          </button>
        </div>
      )}

      {/* Main Runner Body */}
      <div className="flex flex-1 overflow-hidden">
        {/* Left Question Palette */}
        <QuestionPalette />

        {/* Question Workspace */}
        {activeQuestion?.type === "coding" ? (
          <CodingWorkspace question={activeQuestion} />
        ) : activeQuestion ? (
          <McqWorkspace question={activeQuestion} />
        ) : (
          <div className="flex flex-1 items-center justify-center text-muted-foreground">
            No question selected.
          </div>
        )}
      </div>

      {/* Strict Anti-Cheat Enforcer */}
      <StrictEnforcer />

      {/* Proctoring Violation Warning Dialog */}
      <ViolationWarningDialog />

      {/* Submit Confirmation Dialog */}
      <SubmitDialog
        isOpen={isSubmitOpen}
        onClose={() => setIsSubmitOpen(false)}
        onConfirm={handleConfirmSubmit}
      />
    </div>
  );
}
