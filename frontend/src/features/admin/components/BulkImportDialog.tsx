import { useState, type ChangeEvent } from "react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/shared/ui/dialog";
import { Button } from "@/shared/ui/button";
import { bulkImportAdminQuestions } from "../api";
import type { BulkImportResult, CreateQuestionPayload } from "../types";
import { UploadSimple, WarningCircle, CheckCircle } from "@phosphor-icons/react";

type BulkImportDialogProps = {
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
};

export function BulkImportDialog({
  isOpen,
  onClose,
  onSuccess,
}: BulkImportDialogProps) {
  const [jsonText, setJsonText] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [result, setResult] = useState<BulkImportResult | null>(null);

  function handleFileUpload(e: ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (!file) return;

    const reader = new FileReader();
    reader.onload = (event) => {
      const text = event.target?.result as string;
      setJsonText(text);
      setError(null);
    };
    reader.readAsText(file);
  }

  async function handleImport() {
    setError(null);
    setResult(null);

    let parsed: unknown;
    try {
      parsed = JSON.parse(jsonText);
    } catch {
      setError("Invalid JSON format. Please check syntax.");
      return;
    }

    let questionsList: CreateQuestionPayload[];
    if (Array.isArray(parsed)) {
      questionsList = parsed;
    } else if (
      parsed &&
      typeof parsed === "object" &&
      "questions" in parsed &&
      Array.isArray((parsed as { questions: unknown }).questions)
    ) {
      questionsList = (parsed as { questions: CreateQuestionPayload[] }).questions;
    } else {
      setError("JSON must be an array of questions or { questions: [...] }");
      return;
    }

    if (questionsList.length === 0) {
      setError("Array contains no question items.");
      return;
    }

    setIsSubmitting(true);
    try {
      const res = await bulkImportAdminQuestions(questionsList);
      setResult(res);
      if (res.imported > 0) {
        onSuccess();
      }
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : "Bulk import failed.");
    } finally {
      setIsSubmitting(false);
    }
  }

  function handleClose() {
    setJsonText("");
    setError(null);
    setResult(null);
    onClose();
  }

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && handleClose()}>
      <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle className="font-serif text-2xl font-normal">
            Bulk Import Questions
          </DialogTitle>
          <DialogDescription className="text-sm text-muted-foreground">
            Paste a JSON array of questions or upload a .json file.
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 pt-2">
          <div className="flex items-center gap-3">
            <label className="cursor-pointer">
              <Button variant="outline" size="sm" asChild>
                <span>
                  <UploadSimple weight="bold" className="mr-1.5 size-4" />
                  Upload JSON File
                </span>
              </Button>
              <input
                type="file"
                accept=".json"
                className="hidden"
                onChange={handleFileUpload}
              />
            </label>
            <span className="text-xs text-muted-foreground">
              Supports MCQ, Coding, and Interview questions
            </span>
          </div>

          <textarea
            value={jsonText}
            onChange={(e) => setJsonText(e.target.value)}
            placeholder={`[\n  {\n    "title": "Two Sum",\n    "type": "coding",\n    "topic": "dsa",\n    "difficulty": "easy",\n    "statement": "Find two numbers...",\n    "language": "javascript",\n    "testCases": [\n      { "input": "[2,7,11,15], 9", "expectedOutput": "[0,1]", "isSample": true }\n    ]\n  }\n]`}
            className="w-full h-56 rounded-md border border-border bg-muted/20 p-3 font-mono text-xs focus:outline-none focus:ring-1 focus:ring-primary"
          />

          {error && (
            <div className="flex items-start gap-2 rounded-md bg-destructive/10 p-3 text-xs text-destructive">
              <WarningCircle weight="bold" className="size-4 shrink-0 mt-0.5" />
              <span>{error}</span>
            </div>
          )}

          {result && (
            <div className="space-y-2 rounded-md border border-border bg-card p-3 text-xs">
              <div className="flex items-center gap-2 font-medium">
                <CheckCircle weight="bold" className="size-4 text-success" />
                <span>
                  Successfully imported: {result.imported} question
                  {result.imported === 1 ? "" : "s"}
                </span>
              </div>

              {result.failed.length > 0 && (
                <div className="space-y-1 pt-2">
                  <p className="font-medium text-destructive">
                    Failed items ({result.failed.length}):
                  </p>
                  <div className="max-h-32 overflow-y-auto space-y-1">
                    {result.failed.map((fail) => (
                      <div
                        key={fail.index}
                        className="rounded bg-destructive/10 px-2 py-1 text-destructive font-mono text-[11px]"
                      >
                        Item #{fail.index + 1}: {fail.reason}
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </div>
          )}

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="outline" onClick={handleClose} disabled={isSubmitting}>
              {result ? "Done" : "Cancel"}
            </Button>
            <Button
              onClick={handleImport}
              disabled={isSubmitting || !jsonText.trim()}
            >
              {isSubmitting ? "Importing..." : "Validate & Import"}
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
}
