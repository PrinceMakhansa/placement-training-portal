import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter,
} from "@/shared/ui/dialog";
import { Button } from "@/shared/ui/button";
import { WarningCircle } from "@phosphor-icons/react";
import { useTestRunnerStore } from "../runner-store";

export function SubmitDialog({
  isOpen,
  onClose,
  onConfirm,
}: {
  isOpen: boolean;
  onClose: () => void;
  onConfirm: () => void;
}) {
  const { questions, answers, markedForReview, isSubmitting } = useTestRunnerStore();

  let answeredCount = 0;
  for (const q of questions) {
    const ans = answers[q.id];
    if (q.type === "mcq" && ans?.selectedOptionIndex != null) {
      answeredCount++;
    } else if (q.type === "coding" && ans?.code && ans.code.trim().length > 0) {
      answeredCount++;
    }
  }

  const unansweredCount = questions.length - answeredCount;
  const reviewCount = markedForReview.length;

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle className="font-serif text-xl">Submit your test?</DialogTitle>
          <DialogDescription className="space-y-3 pt-2 text-sm text-muted-foreground">
            <p>
              You have answered <strong className="text-foreground">{answeredCount}</strong> of{" "}
              <strong className="text-foreground">{questions.length}</strong> questions.
            </p>
            {unansweredCount > 0 && (
              <p className="flex items-start gap-2 rounded bg-primary/8 p-2 text-xs text-primary">
                <WarningCircle weight="bold" className="mt-0.5 size-3.5 shrink-0" aria-hidden />
                <span>You still have <strong>{unansweredCount} unanswered</strong> questions. Unanswered questions receive 0 points.</span>
              </p>
            )}
            {reviewCount > 0 && (
              <p className="text-xs">
                You have <strong>{reviewCount}</strong> question(s) marked for review.
              </p>
            )}
            <p>Once submitted, your answers will be evaluated and graded immediately.</p>
          </DialogDescription>
        </DialogHeader>
        <DialogFooter className="mt-4 gap-2">
          <Button variant="outline" onClick={onClose} disabled={isSubmitting}>
            Continue test
          </Button>
          <Button onClick={onConfirm} disabled={isSubmitting}>
            {isSubmitting ? "Submitting..." : "Confirm & Submit"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
