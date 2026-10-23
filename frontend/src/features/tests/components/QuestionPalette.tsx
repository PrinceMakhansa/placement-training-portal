import { useTestRunnerStore } from "../runner-store";

export function QuestionPalette() {
  const { questions, currentIndex, setCurrentIndex, answers, markedForReview } =
    useTestRunnerStore();

  let answeredCount = 0;
  for (const q of questions) {
    const ans = answers[q.id];
    if (q.type === "mcq" && ans?.selectedOptionIndex != null) {
      answeredCount++;
    } else if (q.type === "coding" && ans?.code && ans.code.trim().length > 0) {
      answeredCount++;
    }
  }

  const reviewCount = markedForReview.length;
  const remainingCount = questions.length - answeredCount;

  return (
    <aside className="flex w-64 shrink-0 flex-col border-r border-border bg-card">
      <div className="border-b border-border p-4">
        <h3 className="font-mono text-xs font-semibold uppercase tracking-wider text-muted-foreground">
          Questions
        </h3>
        <p className="mt-1 font-mono text-xs text-foreground">
          {answeredCount} answered · {reviewCount} review · {remainingCount} left
        </p>
      </div>

      <div className="grid flex-1 grid-cols-4 content-start gap-2 overflow-y-auto p-4">
        {questions.map((q, idx) => {
          const ans = answers[q.id];
          const isAnswered =
            q.type === "mcq"
              ? ans?.selectedOptionIndex != null
              : Boolean(ans?.code && ans.code.trim().length > 0);
          const isMarked = markedForReview.includes(q.id);
          const isActive = currentIndex === idx;

          let btnClass = "border-border bg-muted/20 text-foreground hover:border-foreground/40";
          if (isAnswered) {
            btnClass = "border-foreground bg-foreground text-background";
          }

          return (
            <button
              key={q.id}
              type="button"
              onClick={() => setCurrentIndex(idx)}
              className={`relative flex aspect-square items-center justify-center rounded border font-mono text-xs font-medium transition-all ${btnClass} ${
                isActive ? "ring-2 ring-foreground ring-offset-2 ring-offset-background" : ""
              }`}
            >
              {idx + 1}
              {isMarked && (
                <span
                  title="Marked for review"
                  className="absolute right-1 top-1 size-1.5 rounded-full bg-yellow-500"
                />
              )}
            </button>
          );
        })}
      </div>

      <div className="space-y-1.5 border-t border-border p-4 font-mono text-[11px] text-muted-foreground">
        <div className="flex items-center gap-2">
          <span className="size-2.5 rounded-sm bg-foreground" />
          <span>Answered</span>
        </div>
        <div className="flex items-center gap-2">
          <span className="size-2.5 rounded-sm border border-border bg-muted/20" />
          <span>Unanswered</span>
        </div>
        <div className="flex items-center gap-2">
          <span className="size-2 rounded-full bg-yellow-500" />
          <span>Marked for review</span>
        </div>
      </div>
    </aside>
  );
}
