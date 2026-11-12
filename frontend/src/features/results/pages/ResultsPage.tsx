import { useEffect, useMemo, useState } from "react";
import { Link, useParams } from "react-router-dom";
import {
  ArrowLeft,
  ArrowRight,
  CaretDown,
  CheckCircle,
  Flag,
  SpinnerGap,
  WarningCircle,
  XCircle,
} from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { cn } from "@/shared/lib/utils";
import { toApiError } from "@/shared/api/errors";
import { TOPIC_LABEL, type Topic } from "@/shared/lib/topics";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { useMyReports } from "@/features/reports/useMyReports";
import { ReportQuestionButton } from "@/features/reports/components/ReportQuestionButton";
import { fetchAttemptResult } from "../api";
import type { FullAttemptResult, FullUserAnswer, TestCaseExecution } from "../types";

function scoreBand(percent: number): "success" | "warning" | "danger" {
  if (percent >= 75) return "success";
  if (percent >= 50) return "warning";
  return "danger";
}

const BAND_CLASSES = {
  success: { bg: "bg-success-bg", fg: "text-success", label: "Strong pass" },
  warning: { bg: "bg-warning-bg", fg: "text-warning", label: "Getting there" },
  danger: { bg: "bg-danger-bg", fg: "text-danger", label: "Needs another pass" },
} as const;

function formatDate(value: string | null | undefined) {
  if (!value) return "—";
  return new Date(value).toLocaleString(undefined, {
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

function formatDuration(startedAt: string, submittedAt: string | null) {
  if (!submittedAt) return "—";
  const minutes = Math.max(
    0,
    Math.round((new Date(submittedAt).getTime() - new Date(startedAt).getTime()) / 60000),
  );
  return `${minutes} min`;
}

function TopicChip({ topic }: { topic: string }) {
  const label = TOPIC_LABEL[topic as Topic] ?? topic;
  return (
    <span className="rounded-full bg-muted/60 px-2.5 py-1 font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
      {label}
    </span>
  );
}

function ExecutionTable({ cases }: { cases: TestCaseExecution[] }) {
  return (
    <div className="overflow-x-auto rounded-lg border border-border">
      <table className="w-full border-collapse text-left">
        <thead>
          <tr className="border-b border-border bg-muted/30">
            {["Case", "Input", "Expected", "Received", "Result"].map((heading) => (
              <th
                key={heading}
                className="px-3 py-2 font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground"
              >
                {heading}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {cases.map((testCase) => (
            <tr key={testCase.caseIndex} className="border-b border-border/70 last:border-b-0">
              <td className="px-3 py-2 font-mono text-xs text-muted-foreground">
                {testCase.isSample ? "sample" : "hidden"} #{testCase.caseIndex + 1}
              </td>
              <td className="max-w-[180px] truncate px-3 py-2 font-mono text-xs">{testCase.input || "—"}</td>
              <td className="max-w-[180px] truncate px-3 py-2 font-mono text-xs">
                {testCase.expectedOutput || "—"}
              </td>
              <td className="max-w-[180px] truncate px-3 py-2 font-mono text-xs">
                {testCase.actualOutput || "—"}
              </td>
              <td className="px-3 py-2">
                <span
                  className={cn(
                    "inline-flex items-center gap-1 rounded-full px-2 py-0.5 font-mono text-[10px] uppercase tracking-[0.08em]",
                    testCase.passed ? "bg-success-bg text-success" : "bg-danger-bg text-danger",
                  )}
                >
                  {testCase.passed ? "pass" : "fail"}
                </span>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {cases.some((testCase) => testCase.error) && (
        <div className="border-t border-border bg-danger-bg/40 px-3 py-2">
          {cases
            .filter((testCase) => testCase.error)
            .map((testCase) => (
              <p key={testCase.caseIndex} className="font-mono text-[11px] text-danger">
                Case {testCase.caseIndex + 1}: {testCase.error}
              </p>
            ))}
        </div>
      )}
    </div>
  );
}

function McqReview({ answer }: { answer: FullUserAnswer }) {
  const options = answer.options ?? [];

  return (
    <div className="space-y-2">
      {options.map((option, index) => {
        const isSelected = answer.selectedOptionIndex === index;
        const isCorrect = answer.correctOptionIndex === index;
        return (
          <div
            key={index}
            className={cn(
              "flex items-start gap-3 rounded-lg border px-3 py-2.5 text-sm",
              isCorrect && "border-success/30 bg-success-bg",
              isSelected && !isCorrect && "border-danger/30 bg-danger-bg",
              !isCorrect && !isSelected && "border-border bg-card",
            )}
          >
            <span className="mt-0.5 font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
              {String.fromCharCode(65 + index)}
            </span>
            <span className="flex-1 text-foreground">{option}</span>
            {isCorrect && <span className="font-mono text-[10px] uppercase text-success">correct</span>}
            {isSelected && !isCorrect && (
              <span className="font-mono text-[10px] uppercase text-danger">your answer</span>
            )}
            {isSelected && isCorrect && (
              <span className="font-mono text-[10px] uppercase text-success">your answer</span>
            )}
          </div>
        );
      })}
      {answer.explanation && (
        <div className="rounded-lg border border-border bg-muted/20 px-3 py-2.5">
          <p className="font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground">
            Explanation
          </p>
          <p className="mt-1 text-sm leading-relaxed text-foreground">{answer.explanation}</p>
        </div>
      )}
    </div>
  );
}

function CodingReview({ answer }: { answer: FullUserAnswer }) {
  return (
    <div className="space-y-3">
      {answer.code ? (
        <pre className="max-h-64 overflow-auto rounded-lg border border-border bg-muted/20 p-3 font-mono text-xs leading-relaxed text-foreground">
          {answer.code}
        </pre>
      ) : (
        <p className="rounded-lg border border-border bg-muted/20 px-3 py-2.5 text-sm text-muted-foreground">
          No code submitted for this question.
        </p>
      )}
      {answer.executionOutput && answer.executionOutput.length > 0 ? (
        <ExecutionTable cases={answer.executionOutput} />
      ) : (
        <p className="text-xs text-muted-foreground">No test case output was recorded.</p>
      )}
      {answer.explanation && (
        <p className="text-sm leading-relaxed text-muted-foreground">{answer.explanation}</p>
      )}
    </div>
  );
}

export function ResultsPage() {
  const { id } = useParams<{ id: string }>();
  const attemptId = Number(id);
  const token = useSessionStore((state) => state.token);
  const { reportedIds, markReported } = useMyReports(token);
  const [result, setResult] = useState<FullAttemptResult | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setIsLoading(true);

    fetchAttemptResult(attemptId)
      .then((data) => {
        if (!cancelled) {
          setResult(data);
          setError(null);
        }
      })
      .catch((err: unknown) => {
        if (!cancelled) {
          const apiError = toApiError(err);
          setError(
            apiError.status === 404 || apiError.status === 403
              ? "We could not find that attempt. It may belong to another session."
              : apiError.message,
          );
        }
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [attemptId]);

  const percent = useMemo(() => {
    if (!result || !result.maxScore || result.score === null) return 0;
    return Math.round((result.score / result.maxScore) * 100);
  }, [result]);

  if (isLoading) {
    return (
      <AppShell className="flex min-h-[60vh] flex-col items-center justify-center">
        <SpinnerGap className="size-8 animate-spin text-muted-foreground" />
        <p className="mt-4 font-mono text-sm text-muted-foreground">Loading your results...</p>
      </AppShell>
    );
  }

  if (error || !result) {
    return (
      <AppShell className="flex min-h-[60vh] flex-col items-center justify-center text-center">
        <WarningCircle weight="bold" className="size-10 text-danger" />
        <h1 className="mt-4 font-serif text-2xl text-foreground">Results unavailable</h1>
        <p className="mt-2 max-w-md text-sm text-muted-foreground">{error ?? "Attempt not found."}</p>
        <div className="mt-6 flex gap-3">
          <Button variant="outline" asChild>
            <Link to="/dashboard">Back to dashboard</Link>
          </Button>
          <Button asChild>
            <Link to="/tests/new">Start a new test</Link>
          </Button>
        </div>
      </AppShell>
    );
  }

  const band = scoreBand(percent);
  const bandClasses = BAND_CLASSES[band];
  const correctCount = result.answers.filter((answer) => answer.isCorrect === true).length;

  return (
    <AppShell className="max-w-[880px]">
      <Link
        to="/dashboard"
        className="mb-8 inline-flex items-center gap-1.5 font-mono text-[11px] uppercase tracking-[0.1em] text-muted-foreground transition-colors hover:text-foreground"
      >
        <ArrowLeft weight="bold" className="size-3.5" />
        Dashboard
      </Link>

      <p className="font-mono text-[11px] uppercase tracking-[0.12em] text-muted-foreground">
        Attempt #{result.attemptId} · {result.testType ?? "test"}
      </p>
      <h1 className="mt-2 max-w-2xl font-serif text-3xl leading-tight tracking-[-0.02em] text-foreground sm:text-4xl">
        Your score sheet
      </h1>

      <div className={cn("mt-8 rounded-xl border border-border p-6 sm:p-8", bandClasses.bg)}>
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <p className={cn("font-mono text-[11px] uppercase tracking-[0.12em]", bandClasses.fg)}>
              {bandClasses.label}
            </p>
            <div className="mt-2 flex items-baseline gap-2">
              <span className="font-mono text-5xl font-semibold text-foreground">
                {result.score ?? 0}
              </span>
              <span className="font-mono text-lg text-muted-foreground">
                / {result.maxScore ?? 0}
              </span>
            </div>
          </div>
          <div className="text-right">
            <p className="font-mono text-3xl font-semibold text-foreground">{percent}%</p>
            <p className="font-mono text-[11px] uppercase tracking-[0.1em] text-muted-foreground">
              {correctCount} of {result.answers.length} fully correct
            </p>
          </div>
        </div>
      </div>

      {(result.isFlagged || result.isAutoSubmitted || result.violations?.length) && (
        <div className="mt-4 space-y-3">
          {result.isFlagged && (
            <div className="rounded-lg border border-danger/25 bg-danger-bg px-4 py-3">
              <p className="flex items-center gap-2 font-mono text-[11px] uppercase tracking-[0.1em] text-danger">
                <Flag weight="bold" className="size-4" />
                Flagged attempt — {result.violationCount} violation
                {result.violationCount === 1 ? "" : "s"}
              </p>
              <p className="mt-1 text-xs text-danger/90">
                This attempt is excluded from the public leaderboard.
              </p>
              {result.violations && result.violations.length > 0 && (
                <ul className="mt-2 flex flex-wrap gap-2">
                  {result.violations.map((violation, index) => (
                    <li
                      key={`${violation.type}-${index}`}
                      className="rounded-full bg-white/60 px-2 py-0.5 font-mono text-[10px] uppercase tracking-[0.08em] text-danger"
                    >
                      {violation.type.replace(/-/g, " ")} · {formatDate(violation.occurredAt)}
                    </li>
                  ))}
                </ul>
              )}
            </div>
          )}
          {result.isAutoSubmitted && (
            <div className="rounded-lg border border-warning/25 bg-warning-bg px-4 py-3 font-mono text-[11px] uppercase tracking-[0.1em] text-warning">
              Auto-submitted when the timer ran out
            </div>
          )}
        </div>
      )}

      <div className="mt-6 flex flex-wrap items-center gap-x-5 gap-y-2 border-y border-border py-3">
        <div className="flex flex-wrap items-center gap-2">
          {(result.testTopics ?? []).map((topic) => (
            <TopicChip key={topic} topic={topic} />
          ))}
        </div>
        <span className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
          {result.mode === "strict" ? "Strict mode" : "Normal mode"}
        </span>
        <span className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
          {formatDuration(result.startedAt, result.submittedAt)}
        </span>
        <span className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
          Submitted {formatDate(result.submittedAt)}
        </span>
      </div>

      {(result.testTopics ?? []).length > 0 && (
        <div className="mt-4 flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
          <span className="font-medium text-foreground">Practice these topics:</span>
          {(result.testTopics ?? []).map((topic) => (
            <Button key={topic} asChild variant="outline" size="sm">
              <Link to={`/tests/new?topics=${encodeURIComponent(topic)}&type=${encodeURIComponent(result.testType ?? "mcq")}`}>
                {TOPIC_LABEL[topic as Topic] ?? topic}
                <ArrowRight weight="bold" />
              </Link>
            </Button>
          ))}
        </div>
      )}

      <section className="mt-8">
        <div className="flex items-baseline justify-between">
          <h2 className="font-serif text-xl text-foreground">Question review</h2>
          <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
            {result.answers.length} questions
          </p>
        </div>

        <ol className="mt-4 space-y-3">
          {result.answers.map((answer, index) => {
            const isCorrect = answer.isCorrect === true;
            return (
              <li key={answer.questionId}>
                <details className="group rounded-xl border border-border bg-card open:shadow-[0_2px_8px_rgba(0,0,0,0.04)]">
                  <summary className="flex cursor-pointer list-none items-start gap-3 px-4 py-4 sm:px-5">
                    <span
                      className={cn(
                        "mt-0.5 flex size-6 shrink-0 items-center justify-center rounded-full",
                        isCorrect ? "bg-success-bg text-success" : "bg-danger-bg text-danger",
                      )}
                    >
                      {isCorrect ? (
                        <CheckCircle weight="bold" className="size-3.5" />
                      ) : (
                        <XCircle weight="bold" className="size-3.5" />
                      )}
                    </span>
                    <span className="min-w-0 flex-1">
                      <span className="flex flex-wrap items-baseline gap-x-2 gap-y-1">
                        <span className="font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground">
                          Q{index + 1} · {answer.type ?? "question"}
                        </span>
                        {answer.topic && <TopicChip topic={answer.topic} />}
                        {answer.scoreAwarded !== null && (
                          <span className="font-mono text-[10px] text-muted-foreground">
                            {answer.scoreAwarded} pt
                          </span>
                        )}
                      </span>
                      <span className="mt-1 block truncate text-sm font-medium text-foreground">
                        {answer.title ?? `Question ${answer.questionId}`}
                      </span>
                    </span>
                    <CaretDown
                      weight="bold"
                      className="mt-1 size-4 shrink-0 text-muted-foreground transition-transform group-open:rotate-180"
                    />
                  </summary>
                  <div className="space-y-4 border-t border-border px-4 pb-5 pt-4 sm:px-5">
                    {answer.statement && (
                      <p className="text-sm leading-relaxed text-muted-foreground">{answer.statement}</p>
                    )}
                    {answer.type === "mcq" ? (
                      <McqReview answer={answer} />
                    ) : (
                      <CodingReview answer={answer} />
                    )}
                    <div className="flex justify-end border-t border-border/70 pt-3">
                      <ReportQuestionButton
                        questionId={answer.questionId}
                        questionTitle={answer.title ?? `Question ${answer.questionId}`}
                        reported={reportedIds.has(answer.questionId)}
                        onReported={markReported}
                      />
                    </div>
                  </div>
                </details>
              </li>
            );
          })}
        </ol>
      </section>

      <div className="mt-10 flex flex-wrap gap-3">
        <Button asChild>
          <Link to="/dashboard">View dashboard</Link>
        </Button>
        <Button variant="outline" asChild>
          <Link to="/tests/new">Configure another test</Link>
        </Button>
      </div>
    </AppShell>
  );
}
