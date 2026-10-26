import { useEffect } from "react";
import type { SanitizedQuestion } from "../runner-types";
import { useTestRunnerStore } from "../runner-store";

const OPTION_LETTERS = ["A", "B", "C", "D", "E"];

export function McqWorkspace({ question }: { question: SanitizedQuestion }) {
  const { answers, selectOption } = useTestRunnerStore();
  const currentAnswer = answers[question.id];
  const selectedIndex = currentAnswer?.selectedOptionIndex ?? null;

  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      // If user is focused on an input/textarea, ignore number keys
      if (
        document.activeElement?.tagName === "INPUT" ||
        document.activeElement?.tagName === "TEXTAREA"
      ) {
        return;
      }

      const num = parseInt(e.key, 10);
      if (!isNaN(num) && num >= 1 && num <= (question.options?.length ?? 4)) {
        selectOption(question.id, num - 1);
      }
    };

    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, [question.id, question.options?.length, selectOption]);

  return (
    <div className="flex-1 overflow-y-auto bg-background p-6 md:p-10">
      <div className="mx-auto max-w-2xl rounded-xl border border-border bg-card p-6 md:p-8">
        <h2 className="text-[22px] font-medium leading-[1.45] text-foreground md:text-[24px]">
          {question.statement}
        </h2>

        <div className="mt-8 space-y-3">
          {question.options?.map((option, idx) => {
            const isSelected = selectedIndex === idx;
            return (
              <button
                key={idx}
                type="button"
                onClick={() => selectOption(question.id, idx)}
                className={`flex w-full items-center gap-4 rounded-lg border p-4 text-left transition-all ${
                  isSelected
                    ? "border-primary bg-primary/8"
                    : "border-border hover:border-primary/30 hover:bg-secondary"
                }`}
              >
                <div
                  className={`flex size-7 shrink-0 items-center justify-center rounded font-mono text-xs font-semibold ${
                    isSelected
                      ? "bg-primary text-primary-foreground"
                      : "bg-secondary text-muted-foreground"
                  }`}
                >
                  {OPTION_LETTERS[idx] ?? idx + 1}
                </div>
                <span className="text-sm font-medium text-foreground">{option}</span>
              </button>
            );
          })}
        </div>

        <p className="mt-6 text-center font-mono text-xs text-muted-foreground">
          Tip: Press numbers <kbd className="rounded border px-1">1</kbd>&ndash;
          <kbd className="rounded border px-1">4</kbd> on your keyboard to pick an option.
        </p>
      </div>
    </div>
  );
}
