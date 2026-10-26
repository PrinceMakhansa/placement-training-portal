import type { PublicQuestion } from "../types";
import { TOPIC_LABEL, type Topic } from "@/shared/lib/topics";
import { ReportQuestionButton } from "@/features/reports/components/ReportQuestionButton";

type QuestionCardProps = {
  question: PublicQuestion;
  reported?: boolean;
  onReported?: (questionId: number) => void;
};

const TYPE_LABELS: Record<string, string> = {
  mcq: "Multiple choice",
  coding: "Coding problem",
  "interview-prompt": "Interview prompt",
};

export function QuestionCard({ question, reported = false, onReported }: QuestionCardProps) {
  return (
    <article className="group border-t border-border py-6">
      <div className="flex flex-wrap items-center justify-between gap-2 font-mono text-[11.5px] text-muted-foreground">
        <div className="flex flex-wrap items-center gap-3">
          <span className="text-primary">
            {TOPIC_LABEL[question.topic as Topic] ?? question.topic}
          </span>
          <span className="text-border">/</span>
          <span>{question.difficulty}</span>
        </div>
        <span>{TYPE_LABELS[question.type] ?? question.type}</span>
      </div>

      <h3 className="mt-3 font-serif text-[24px] leading-[1.15] tracking-[-0.015em] text-foreground transition-colors group-hover:text-primary">
        {question.title}
      </h3>

      <p className="mt-2 line-clamp-3 text-[15px] leading-[1.6] text-body">
        {question.statement}
      </p>

      {question.type === "mcq" && question.options && (
        <div className="mt-4 grid grid-cols-1 gap-x-4 gap-y-0 sm:grid-cols-2">
          {question.options.map((opt, idx) => (
            <div
              key={idx}
              className="flex items-baseline gap-2 border-t border-inner-line py-2 text-[13px] text-body"
            >
              <span className="font-mono text-[11px] text-muted-foreground">
                {String.fromCharCode(65 + idx)}
              </span>
              <span className="truncate">{opt}</span>
            </div>
          ))}
        </div>
      )}

      {question.type === "coding" && (
        <div className="mt-4 flex flex-wrap items-center gap-3 border-t border-inner-line pt-3 font-mono text-[11.5px] text-muted-foreground">
          <span>{question.language ?? "code"}</span>
          {question.testCases && (
            <span>
              {question.testCases.length} sample test case
              {question.testCases.length === 1 ? "" : "s"}
            </span>
          )}
        </div>
      )}

      {question.type === "interview-prompt" && question.expectedPoints && (
        <div className="mt-4 border-t border-inner-line pt-3 font-mono text-[11.5px] text-muted-foreground">
          {question.expectedPoints.length} evaluation points
        </div>
      )}

      {onReported && (
        <div className="mt-4 flex justify-end border-t border-inner-line pt-3">
          <ReportQuestionButton
            questionId={question.id}
            questionTitle={question.title}
            reported={reported}
            onReported={onReported}
          />
        </div>
      )}
    </article>
  );
}
