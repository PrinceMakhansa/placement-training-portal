import { useEffect, useState } from "react";
import { Fire, X } from "@phosphor-icons/react";
import { DailyQuestionDialog } from "@/features/landing/components/DailyQuestionDialog";

const DISMISS_KEY = "placeprep_daily_prompt_dismissed";
const SHOW_DELAY_MS = 2200;

export function DailyQuestionPrompt() {
  const [isExpanded, setIsExpanded] = useState(false);
  const [isDismissed, setIsDismissed] = useState(() =>
    typeof window !== "undefined" && window.sessionStorage.getItem(DISMISS_KEY) === "true",
  );

  useEffect(() => {
    if (isDismissed) {
      return;
    }

    const timer = window.setTimeout(() => setIsExpanded(true), SHOW_DELAY_MS);
    return () => window.clearTimeout(timer);
  }, [isDismissed]);

  function dismiss() {
    window.sessionStorage.setItem(DISMISS_KEY, "true");
    setIsDismissed(true);
    setIsExpanded(false);
  }

  return (
    <>
      <DailyQuestionDialog
        trigger={
          <button
            type="button"
            aria-label="Open question of the day"
            title="Question of the day"
            onClick={() => window.sessionStorage.setItem(DISMISS_KEY, "true")}
            className="fixed bottom-4 right-4 z-40 grid size-11 place-items-center rounded-full border border-warning/30 bg-warning-bg text-warning shadow-hover transition-transform hover:-translate-y-0.5 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-warning/40 sm:bottom-6 sm:right-6 sm:size-12"
          >
            <Fire weight="bold" className="size-5" aria-hidden />
            <span className="sr-only">Question of the day</span>
          </button>
        }
      />

      {isExpanded && (
        <aside
          role="status"
          aria-label="Question of the day"
          className="fixed bottom-24 left-4 right-4 z-40 rounded-xl border border-warning/30 bg-card p-3 shadow-hover sm:bottom-6 sm:left-auto sm:right-24 sm:w-[360px] sm:p-4"
        >
          <div className="flex items-start gap-3">
            <span className="mt-0.5 flex size-9 shrink-0 items-center justify-center rounded-lg bg-warning-bg text-warning">
              <Fire weight="bold" className="size-5" aria-hidden />
            </span>
            <div className="min-w-0 flex-1">
              <p className="font-mono text-[10px] uppercase text-warning">Question of the day</p>
              <p className="mt-1 text-sm font-semibold leading-snug text-foreground">
                One question. Keep the streak alive.
              </p>
              <DailyQuestionDialog
                trigger={
                  <button
                    type="button"
                    onClick={() => window.sessionStorage.setItem(DISMISS_KEY, "true")}
                    className="mt-3 inline-flex items-center justify-center rounded-md bg-primary px-3 py-2 text-xs font-medium text-primary-foreground transition-colors hover:bg-primary-hover focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/30"
                  >
                    Answer now
                  </button>
                }
              />
            </div>
            <button
              type="button"
              onClick={dismiss}
              aria-label="Dismiss daily question prompt"
              className="rounded-md p-1 text-muted-foreground transition-colors hover:bg-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
            >
              <X weight="bold" className="size-4" aria-hidden />
            </button>
          </div>
        </aside>
      )}
    </>
  );
}
