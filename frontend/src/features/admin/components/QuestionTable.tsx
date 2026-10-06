import { useState } from "react";
import type { AdminQuestion } from "../types";
import { Badge } from "@/shared/ui/badge";
import { Button } from "@/shared/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/shared/ui/dialog";
import {
  TOPIC_LABEL,
  topicPastelClasses,
  type Topic,
} from "@/shared/lib/topics";
import { cn } from "@/shared/lib/utils";
import { PencilSimple, Trash, WarningCircle } from "@phosphor-icons/react";

type QuestionTableProps = {
  questions: AdminQuestion[];
  onEdit: (question: AdminQuestion) => void;
  onDelete: (id: number) => Promise<void>;
};

export function QuestionTable({
  questions,
  onEdit,
  onDelete,
}: QuestionTableProps) {
  const [deletingId, setDeletingId] = useState<number | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  async function handleConfirmDelete() {
    if (!deletingId) return;
    setIsDeleting(true);
    setDeleteError(null);
    try {
      await onDelete(deletingId);
      setDeletingId(null);
    } catch (err: unknown) {
      setDeleteError(
        err instanceof Error ? err.message : "Failed to delete question."
      );
    } finally {
      setIsDeleting(false);
    }
  }

  return (
    <div className="space-y-4">
      <div className="rounded-xl border border-border bg-card overflow-x-auto shadow-sm">
        <table className="w-full text-left text-sm">
          <thead className="border-b border-border bg-muted/40 font-mono text-xs uppercase text-muted-foreground">
            <tr>
              <th className="py-3 px-4">Title</th>
              <th className="py-3 px-4">Topic</th>
              <th className="py-3 px-4">Type</th>
              <th className="py-3 px-4">Difficulty</th>
              <th className="py-3 px-4">Status</th>
              <th className="py-3 px-4 text-right">Actions</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-border">
            {questions.map((q) => {
              const pastel = topicPastelClasses(q.topic as Topic) ?? {
                bg: "bg-muted",
                fg: "text-muted-foreground",
              };
              return (
                <tr
                  key={q.id}
                  className="transition-colors hover:bg-muted/20"
                >
                  <td className="py-3 px-4">
                    <p className="font-medium text-foreground line-clamp-1">
                      {q.title}
                    </p>
                    <p className="line-clamp-1 text-xs text-muted-foreground">
                      {q.statement}
                    </p>
                  </td>
                  <td className="py-3 px-4">
                    <span
                      className={cn(
                        "rounded-full px-2 py-0.5 font-mono text-[11px] font-medium uppercase tracking-[0.04em]",
                        pastel.bg,
                        pastel.fg
                      )}
                    >
                      {TOPIC_LABEL[q.topic as Topic] ?? q.topic}
                    </span>
                  </td>
                  <td className="py-3 px-4 font-mono text-xs text-muted-foreground">
                    {q.type}
                  </td>
                  <td className="py-3 px-4">
                    <span className="font-mono text-xs capitalize text-muted-foreground">
                      {q.difficulty}
                    </span>
                  </td>
                  <td className="py-3 px-4">
                    <Badge
                      variant="outline"
                      className={cn(
                        "text-[11px] capitalize",
                        q.status === "approved"
                          ? "border-success/30 text-success bg-success-bg"
                          : q.status === "rejected"
                          ? "border-destructive/30 text-destructive bg-destructive/10"
                          : "border-warning/30 text-warning bg-warning-bg"
                      )}
                    >
                      {q.status}
                    </Badge>
                  </td>
                  <td className="py-3 px-4 text-right">
                    <div className="flex items-center justify-end gap-1">
                      <Button
                        variant="ghost"
                        size="sm"
                        onClick={() => onEdit(q)}
                        className="h-8 w-8 p-0"
                        title="Edit question"
                      >
                        <PencilSimple weight="bold" className="size-4" />
                      </Button>
                      <Button
                        variant="ghost"
                        size="sm"
                        onClick={() => setDeletingId(q.id)}
                        className="h-8 w-8 p-0 text-destructive hover:bg-destructive/10"
                        title="Delete question"
                      >
                        <Trash weight="bold" className="size-4" />
                      </Button>
                    </div>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>

      {/* Delete confirmation dialog */}
      <Dialog
        open={deletingId !== null}
        onOpenChange={(open) => !open && setDeletingId(null)}
      >
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="font-serif text-xl font-normal">
              Delete Question?
            </DialogTitle>
            <DialogDescription className="text-sm text-muted-foreground">
              Are you sure you want to delete this question? This action cannot be
              undone.
            </DialogDescription>
          </DialogHeader>

          {deleteError && (
            <div className="flex items-start gap-2 rounded-md bg-destructive/10 p-3 text-xs text-destructive">
              <WarningCircle weight="bold" className="size-4 shrink-0 mt-0.5" />
              <span>{deleteError}</span>
            </div>
          )}

          <div className="flex justify-end gap-2 pt-2">
            <Button
              variant="outline"
              onClick={() => setDeletingId(null)}
              disabled={isDeleting}
            >
              Cancel
            </Button>
            <Button
              variant="destructive"
              onClick={handleConfirmDelete}
              disabled={isDeleting}
            >
              {isDeleting ? "Deleting..." : "Delete"}
            </Button>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
