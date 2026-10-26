import { useState } from "react";
import { Flag } from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { ReportQuestionDialog } from "./ReportQuestionDialog";

type ReportQuestionButtonProps = {
  questionId: number;
  questionTitle: string;
  reported: boolean;
  onReported: (questionId: number) => void;
  className?: string;
};

export function ReportQuestionButton({
  questionId,
  questionTitle,
  reported,
  onReported,
  className,
}: ReportQuestionButtonProps) {
  const token = useSessionStore((state) => state.token);
  const openModal = useSessionStore((state) => state.openModal);
  const [open, setOpen] = useState(false);

  function handleClick() {
    if (!token) {
      openModal();
      return;
    }

    setOpen(true);
  }

  if (reported) {
    return (
      <span
        className={cn(
          "inline-flex items-center gap-1.5 rounded-full bg-warning-bg px-2 py-1 font-mono text-[10px] uppercase tracking-[0.08em] text-warning",
          className,
        )}
      >
        <Flag weight="bold" className="size-3" />
        Reported
      </span>
    );
  }

  return (
    <>
      <button
        type="button"
        onClick={handleClick}
        className={cn(
          "inline-flex items-center gap-1.5 font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground transition-colors hover:text-foreground",
          className,
        )}
      >
        <Flag weight="bold" className="size-3" />
        Report
      </button>
      <ReportQuestionDialog
        questionId={questionId}
        questionTitle={questionTitle}
        open={open}
        onOpenChange={setOpen}
        onReported={onReported}
      />
    </>
  );
}
