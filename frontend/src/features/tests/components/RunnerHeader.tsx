import { useState, useEffect } from "react";
import { Link } from "react-router-dom";
import {
  ArrowLeft,
  Clock,
  CheckCircle,
  WarningCircle,
  SpinnerGap,
  ShieldCheck,
  ShieldWarning,
  Flag,
} from "@phosphor-icons/react";
import { Button } from "@/shared/ui/button";
import { Badge } from "@/shared/ui/badge";
import { useTestRunnerStore } from "../runner-store";

function formatTime(seconds: number): string {
  const m = Math.floor(seconds / 60);
  const s = seconds % 60;
  return `${m.toString().padStart(2, "0")}:${s.toString().padStart(2, "0")}`;
}

export function RunnerHeader({
  onSubmitClick,
  onTimeUp,
}: {
  onSubmitClick: () => void;
  onTimeUp: () => void;
}) {
  const {
    mode,
    expiresAt,
    clockSkewMs,
    autosaveStatus,
    isSubmitting,
    violationCount,
    isFlagged,
  } = useTestRunnerStore();
  const [secondsRemaining, setSecondsRemaining] = useState<number>(0);

  useEffect(() => {
    if (!expiresAt) return;

    const targetMs = new Date(expiresAt).getTime();

    const updateTimer = () => {
      const nowEstimated = Date.now() + clockSkewMs;
      const diffSecs = Math.max(0, Math.floor((targetMs - nowEstimated) / 1000));
      setSecondsRemaining(diffSecs);

      if (diffSecs === 0) {
        onTimeUp();
      }
    };

    updateTimer();
    const interval = setInterval(updateTimer, 1000);
    return () => clearInterval(interval);
  }, [expiresAt, clockSkewMs, onTimeUp]);

  const isLowTime = secondsRemaining > 0 && secondsRemaining < 300;

  return (
    <header className="flex h-14 shrink-0 items-center justify-between border-b border-border bg-card px-4 md:px-6">
      <div className="flex items-center gap-3">
        <Button
          variant="ghost"
          size="sm"
          asChild
          className="h-8 gap-1.5 px-2 text-muted-foreground hover:text-foreground"
          onClick={(e) => {
            if (!window.confirm("Exit test? Your test timer will keep running on the server.")) {
              e.preventDefault();
            }
          }}
        >
          <Link to="/questions">
            <ArrowLeft className="size-4" />
            <span className="hidden sm:inline">Exit</span>
          </Link>
        </Button>

        <span className="text-border">/</span>

        <span className="font-serif text-sm font-medium text-foreground">Practice Test</span>
        <Badge variant={mode === "strict" ? "destructive" : "secondary"} className="uppercase font-mono text-[11px]">
          {mode}
        </Badge>
        {mode === "strict" && (
          <div
            className={`flex items-center gap-1 rounded-md border px-2 py-0.5 font-mono text-xs font-semibold ${
              isFlagged || violationCount >= 3
                ? "border-red-500/40 bg-red-500/10 text-red-600 animate-pulse"
                : violationCount > 0
                ? "border-amber-500/40 bg-amber-500/10 text-amber-600"
                : "border-border bg-muted/30 text-muted-foreground"
            }`}
          >
            {isFlagged || violationCount >= 3 ? (
              <>
                <Flag weight="fill" className="size-3.5 text-red-600" />
                <span>Flagged ({violationCount} violations)</span>
              </>
            ) : violationCount > 0 ? (
              <>
                <ShieldWarning weight="fill" className="size-3.5 text-amber-600" />
                <span>{violationCount}/3 violations</span>
              </>
            ) : (
              <>
                <ShieldCheck weight="bold" className="size-3.5 text-muted-foreground" />
                <span>0/3 violations</span>
              </>
            )}
          </div>
        )}
      </div>

      <div className="flex items-center gap-3 md:gap-4">
        {/* Autosave Status */}
        <div className="hidden items-center gap-1.5 font-mono text-xs text-muted-foreground sm:flex">
          {autosaveStatus === "saving" && (
            <>
              <SpinnerGap className="size-3.5 animate-spin" />
              <span>Saving...</span>
            </>
          )}
          {autosaveStatus === "saved" && (
            <>
              <CheckCircle weight="fill" className="size-3.5 text-green-600" />
              <span>Saved</span>
            </>
          )}
          {autosaveStatus === "error" && (
            <>
              <WarningCircle weight="fill" className="size-3.5 text-danger" />
              <span className="text-danger">Save failed</span>
            </>
          )}
        </div>

        {/* Server Authoritative Timer */}
        <div
          className={`flex items-center gap-1.5 rounded-md border px-3 py-1 font-mono text-xs font-semibold ${
            isLowTime
              ? "border-red-300 bg-red-50 text-red-700 animate-pulse"
              : "border-border bg-muted/30 text-foreground"
          }`}
        >
          <Clock weight="bold" className="size-3.5" />
          <span>{formatTime(secondsRemaining)}</span>
        </div>

        {/* Submit Action */}
        <Button
          size="sm"
          onClick={onSubmitClick}
          disabled={isSubmitting}
          className="h-8 px-3 font-mono text-xs"
        >
          {isSubmitting ? (
            <>
              <SpinnerGap className="size-3.5 animate-spin" />
              Submitting
            </>
          ) : (
            "Submit test"
          )}
        </Button>
      </div>
    </header>
  );
}
