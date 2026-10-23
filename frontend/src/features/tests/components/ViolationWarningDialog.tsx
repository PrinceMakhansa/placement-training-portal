import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter,
} from "@/shared/ui/dialog";
import { Button } from "@/shared/ui/button";
import { WarningCircle, ShieldWarning, Flag } from "@phosphor-icons/react";
import { useTestRunnerStore } from "../runner-store";

export function ViolationWarningDialog() {
  const { activeViolationWarning, dismissViolationWarning } = useTestRunnerStore();

  if (!activeViolationWarning) return null;

  const { count, isFlagged, requiresFullscreen, type } = activeViolationWarning;
  const isFinalStrike = isFlagged || count >= 3;
  const isSecondStrike = count === 2 && !isFinalStrike;

  const handleAcknowledge = () => {
    if (requiresFullscreen || !document.fullscreenElement) {
      if (document.documentElement.requestFullscreen) {
        document.documentElement.requestFullscreen().catch(() => {
          // Handled silently
        });
      }
    }
    dismissViolationWarning();
  };

  return (
    <Dialog open={true} onOpenChange={() => {}}>
      <DialogContent
        className="max-w-md border-border bg-card shadow-xl"
        onPointerDownOutside={(e) => e.preventDefault()}
        onEscapeKeyDown={(e) => e.preventDefault()}
      >
        <DialogHeader>
          <div className="flex items-center gap-3">
            <div
              className={`flex size-10 items-center justify-center rounded-full ${
                isFinalStrike
                  ? "bg-red-500/10 text-red-600"
                  : isSecondStrike
                  ? "bg-amber-500/10 text-amber-600"
                  : "bg-yellow-500/10 text-yellow-600"
              }`}
            >
              {isFinalStrike ? (
                <Flag weight="fill" className="size-5" />
              ) : isSecondStrike ? (
                <ShieldWarning weight="fill" className="size-5" />
              ) : (
                <WarningCircle weight="fill" className="size-5" />
              )}
            </div>
            <div>
              <DialogTitle className="font-serif text-lg font-semibold text-foreground">
                {isFinalStrike
                  ? `Attempt Flagged (${count}/3 Violations)`
                  : isSecondStrike
                  ? `Urgent Warning (${count}/3 Violations)`
                  : `Proctoring Warning (${count}/3 Violations)`}
              </DialogTitle>
              <span className="font-mono text-xs uppercase tracking-wider text-muted-foreground">
                Trigger: {type}
              </span>
            </div>
          </div>

          <DialogDescription className="space-y-3 pt-3 text-sm leading-relaxed text-muted-foreground">
            {isFinalStrike ? (
              <p className="rounded-lg border border-red-500/20 bg-red-500/5 p-3 text-red-700 dark:text-red-400">
                You have reached <strong>3 violations</strong>. This attempt has been permanently
                flagged and disqualified from the public leaderboard. You may still finish and submit
                your test for practice.
              </p>
            ) : isSecondStrike ? (
              <p className="rounded-lg border border-amber-500/20 bg-amber-500/5 p-3 text-amber-800 dark:text-amber-300">
                This is your <strong>second strike</strong>. One more violation will immediately flag
                your attempt and disqualify you from all placement leaderboards.
              </p>
            ) : (
              <p className="rounded-lg border border-yellow-500/20 bg-yellow-500/5 p-3 text-yellow-800 dark:text-yellow-300">
                A proctoring violation was recorded. Switching browser tabs, leaving fullscreen,
                and copy/pasting are strictly prohibited in Strict Mode.
              </p>
            )}

            {requiresFullscreen && (
              <p className="text-xs font-medium text-foreground">
                You must return to fullscreen mode to continue your test.
              </p>
            )}
          </DialogDescription>
        </DialogHeader>

        <DialogFooter className="mt-4">
          <Button
            onClick={handleAcknowledge}
            className="w-full font-mono text-xs"
            variant={isFinalStrike ? "destructive" : "default"}
          >
            {requiresFullscreen
              ? isFinalStrike
                ? "Return to Fullscreen & Continue"
                : "Return to Fullscreen"
              : isFinalStrike
              ? "Continue Test"
              : "I Understand"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
