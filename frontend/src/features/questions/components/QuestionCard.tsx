import type { PublicQuestion } from "../types";
import { Badge } from "@/shared/ui/badge";
import { Card, CardContent, CardHeader, CardTitle } from "@/shared/ui/card";
import {
  TOPIC_LABEL,
  topicPastelClasses,
  type Topic,
} from "@/shared/lib/topics";
import { cn } from "@/shared/lib/utils";
import { ReportQuestionButton } from "@/features/reports/components/ReportQuestionButton";

type QuestionCardProps = {
  question: PublicQuestion;
  reported?: boolean;
  onReported?: (questionId: number) => void;
};

const DIFFICULTY_VARIANTS: Record<
  string,
  { label: string; className: string }
> = {
  easy: {
    label: "Easy",
    className: "border-success/30 bg-success-bg text-success",
  },
  medium: {
    label: "Medium",
    className: "border-warning/30 bg-warning-bg text-warning",
  },
  hard: {
    label: "Hard",
    className: "border-destructive/30 bg-destructive/10 text-destructive",
  },
};

const TYPE_LABELS: Record<string, string> = {
  mcq: "Multiple Choice",
  coding: "Coding Problem",
  "interview-prompt": "Interview Prompt",
};

export function QuestionCard({ question, reported = false, onReported }: QuestionCardProps) {
  const pastel = topicPastelClasses(question.topic as Topic) ?? {
    bg: "bg-muted",
    fg: "text-muted-foreground",
  };
  const diff = DIFFICULTY_VARIANTS[question.difficulty] ?? {
    label: question.difficulty,
    className: "bg-muted text-muted-foreground",
  };

  return (
    <Card className="transition-all duration-200 hover:border-foreground/20 hover:shadow-sm">
      <CardHeader className="space-y-2 pb-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div className="flex flex-wrap items-center gap-1.5">
            <span
              className={cn(
                "rounded-full px-2.5 py-0.5 font-mono text-[11px] font-medium uppercase tracking-[0.04em]",
                pastel.bg,
                pastel.fg
              )}
            >
              {TOPIC_LABEL[question.topic as Topic] ?? question.topic}
            </span>
            <Badge
              variant="outline"
              className={cn("text-[11px] font-medium capitalize", diff.className)}
            >
              {diff.label}
            </Badge>
          </div>
          <span className="font-mono text-xs text-muted-foreground">
            {TYPE_LABELS[question.type] ?? question.type}
          </span>
        </div>
        <CardTitle className="font-serif text-lg font-medium leading-snug tracking-tight text-foreground">
          {question.title}
        </CardTitle>
      </CardHeader>
      <CardContent className="space-y-3">
        <p className="line-clamp-3 text-sm text-muted-foreground">
          {question.statement}
        </p>

        {question.type === "mcq" && question.options && (
          <div className="space-y-1.5 pt-1">
            <span className="font-mono text-xs text-muted-foreground">
              {question.options.length} options
            </span>
            <div className="grid grid-cols-1 gap-1.5 sm:grid-cols-2">
              {question.options.map((opt, idx) => (
                <div
                  key={idx}
                  className="rounded-md border border-border/60 bg-muted/30 px-2.5 py-1.5 text-xs text-foreground/80 truncate"
                >
                  <span className="font-mono text-muted-foreground mr-1.5">
                    {String.fromCharCode(65 + idx)}.
                  </span>
                  {opt}
                </div>
              ))}
            </div>
          </div>
        )}

        {question.type === "coding" && (
          <div className="flex flex-wrap items-center gap-3 pt-1 text-xs text-muted-foreground">
            <span className="font-mono bg-muted/60 px-2 py-0.5 rounded">
              {question.language ?? "code"}
            </span>
            {question.testCases && (
              <span>
                {question.testCases.length} sample test case
                {question.testCases.length === 1 ? "" : "s"}
              </span>
            )}
          </div>
        )}

        {question.type === "interview-prompt" && question.expectedPoints && (
          <div className="pt-1 text-xs text-muted-foreground">
            <span className="font-mono">
              {question.expectedPoints.length} evaluation points
            </span>
          </div>
        )}

        {onReported && (
          <div className="flex justify-end border-t border-border/70 pt-3">
            <ReportQuestionButton
              questionId={question.id}
              questionTitle={question.title}
              reported={reported}
              onReported={onReported}
            />
          </div>
        )}
      </CardContent>
    </Card>
  );
}
