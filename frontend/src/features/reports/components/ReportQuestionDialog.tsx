import { useState } from "react";
import { Flag, SpinnerGap } from "@phosphor-icons/react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/shared/ui/dialog";
import { Button } from "@/shared/ui/button";
import { cn } from "@/shared/lib/utils";
import { toApiError } from "@/shared/api/errors";
import { createQuestionReport } from "../api";
import { REPORT_REASONS, type ReportReason } from "../types";

type ReportQuestionDialogProps = {
  questionId: number;
  questionTitle: string;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onReported: (questionId: number) => void;
};

export function ReportQuestionDialog({
  questionId,
  questionTitle,
  open,
  onOpenChange,
  onReported,
}: ReportQuestionDialogProps) {
  const [reason, setReason] = useState<ReportReason>("wrong-answer");
  const [details, setDetails] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit() {
    setIsSubmitting(true);
    setError(null);

    try {
      await createQuestionReport(questionId, reason, details.trim() || null);
      onReported(questionId);
      setDetails("");
      onOpenChange(false);
    } catch (err: unknown) {
      const apiError = toApiError(err);
      if (apiError.status === 409) {
        onReported(questionId);
        onOpenChange(false);
      } else {
        setError(apiError.message);
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="font-serif text-xl">Report this question</DialogTitle>
          <DialogDescription className="text-sm text-muted-foreground">
            {questionTitle}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4">
          <fieldset className="space-y-2">
            <legend className="font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground">
              Reason
            </legend>
            {REPORT_REASONS.map((option) => (
              <label
                key={option.value}
                className={cn(
                  "flex cursor-pointer items-center gap-2.5 rounded-lg border px-3 py-2 text-sm transition-colors",
                  reason === option.value
                    ? "border-foreground/30 bg-muted/40 text-foreground"
                    : "border-border text-muted-foreground hover:border-foreground/20",
                )}
              >
                <input
                  type="radio"
                  name="report-reason"
                  value={option.value}
                  checked={reason === option.value}
                  onChange={() => setReason(option.value)}
                  className="accent-foreground"
                />
                {option.label}
              </label>
            ))}
          </fieldset>

          <label className="block space-y-1.5">
            <span className="font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground">
              Details (optional)
            </span>
            <textarea
              value={details}
              onChange={(event) => setDetails(event.target.value)}
              maxLength={500}
              rows={3}
              placeholder="What looks wrong? The admin queue reads this."
              className="w-full resize-none rounded-lg border border-border bg-background px-3 py-2 text-sm text-foreground outline-none focus-visible:ring-2 focus-visible:ring-ring/40"
            />
          </label>

          {error && <p className="text-xs text-danger">{error}</p>}
        </div>

        <DialogFooter>
          <Button variant="ghost" onClick={() => onOpenChange(false)} disabled={isSubmitting}>
            Cancel
          </Button>
          <Button onClick={handleSubmit} disabled={isSubmitting}>
            {isSubmitting ? (
              <>
                <SpinnerGap className="animate-spin" />
                Sending
              </>
            ) : (
              <>
                <Flag weight="bold" />
                Send report
              </>
            )}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
