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

export function TestRunnerPage() {
  const { id } = useParams<{ id: string }>();
  const testId = id ? parseInt(id, 10) : null;
  const isInvalidId = !testId || isNaN(testId);

  const [isLoading, setIsLoading] = useState(!isInvalidId);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [isSubmitOpen, setIsSubmitOpen] = useState(false);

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
      try {
        const startData = await startTestAttempt(testId!);
        if (isMounted) {
          initFromStart(startData);
          setIsLoading(false);
        }
      } catch (err: unknown) {
        const apiErr = toApiError(err);

        // If attempt is already in-progress, resume from progress
        if (apiErr.code === "ATTEMPT_IN_PROGRESS" || apiErr.status === 409) {
          try {
            const progressData = await fetchAttemptProgress(testId!);
            if (isMounted) {
              initFromProgress(progressData);
              setIsLoading(false);
            }
            return;
          } catch {
            // Fall through to error
          }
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
    } catch {
      // Handled in store
    }
  }, [submitTestAttempt]);

  const handleConfirmSubmit = async () => {
    try {
      await submitTestAttempt(false);
      setIsSubmitOpen(false);
    } catch (err: unknown) {
      const apiErr = toApiError(err);
      alert(`Submission failed: ${apiErr.message}`);
    }
  };

  if (isInvalidId) {
    return (
      <div className="flex h-screen flex-col items-center justify-center bg-background p-6">
        <div className="mx-auto max-w-md rounded-xl border border-danger/20 bg-danger-bg p-6 text-center text-danger">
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
      <div className="flex h-screen flex-col items-center justify-center bg-background p-6">
        <SpinnerGap className="size-8 animate-spin text-muted-foreground" />
        <p className="mt-4 font-mono text-sm text-muted-foreground">Preparing your test paper...</p>
      </div>
    );
  }

  if (loadError) {
    return (
      <div className="flex h-screen flex-col items-center justify-center bg-background p-6">
        <div className="mx-auto max-w-md rounded-xl border border-danger/20 bg-danger-bg p-6 text-center text-danger">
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
      <div className="flex min-h-screen flex-col items-center justify-center bg-background p-6">
        <div className="mx-auto max-w-md rounded-xl border border-border bg-card p-8 text-center shadow-sm">
          <CheckCircle weight="fill" className="mx-auto size-12 text-green-600" />
          <h2 className="mt-4 font-serif text-2xl text-foreground">Test Completed</h2>
          <p className="mt-2 text-sm text-muted-foreground">
            {submitResult.isAutoSubmitted
              ? "Time expired. Your answers were automatically submitted and graded."
              : "Your test attempt has been submitted and graded successfully."}
          </p>

          {submitResult.isFlagged && (
            <div className="mt-4 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-xs font-semibold text-red-600">
              🚩 Flagged Attempt — 3 or more proctoring violations recorded. Result is excluded from public leaderboards.
            </div>
          )}

          <div className="mt-6 rounded-lg border border-border bg-muted/20 p-4">
            <span className="font-mono text-xs uppercase tracking-wider text-muted-foreground">
              Final Score
            </span>
            <div className="mt-1 font-mono text-3xl font-bold text-foreground">
              {submitResult.score} <span className="text-sm font-normal text-muted-foreground">/ {submitResult.maxScore}</span>
            </div>
          </div>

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
    <div className="flex h-screen flex-col overflow-hidden bg-background">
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
              <Badge variant="outline" className="text-[10px] uppercase">
                {activeQuestion.type}
              </Badge>
              <Badge variant="secondary" className="text-[10px] uppercase">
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
                  ? "text-yellow-600 hover:text-yellow-700 bg-yellow-50"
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
