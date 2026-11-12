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
import { CheckCircle, UploadSimple, WarningCircle } from "@phosphor-icons/react";

type BulkImportDialogProps = {
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
};

const EXAMPLE_JSON = `[
  {
    "title": "Two Sum",
    "type": "coding",
    "topic": "dsa",
    "difficulty": "easy",
    "statement": "Find two indices whose values add up to the target.",
    "language": "javascript",
    "starterCode": "function twoSum(nums, target) {\n  // your code here\n}",
    "testCases": [
      { "input": "[2,7,11,15], 9", "expectedOutput": "[0,1]", "isSample": true },
      { "input": "[3,2,4], 6", "expectedOutput": "[1,2]", "isSample": false }
    ],
    "explanation": "Use a hash map for O(n) lookup.",
    "status": "approved",
    "source": "admin"
  },
  {
    "title": "Binary Search Invariant",
    "type": "mcq",
    "topic": "dsa",
    "difficulty": "medium",
    "statement": "What must remain true after each binary-search iteration?",
    "options": ["The array is empty", "The target remains inside the interval", "The pointers are equal", "The midpoint is exclude"],
    "correctOptionIndex": 1,
    "explanation": "The invariant narrows the search interval while keeping the target possible.",
    "status": "approved",
    "source": "admin"
  }
]`;

export function BulkImportDialog({
  isOpen,
  onClose,
  onSuccess,
}: BulkImportDialogProps) {
  const [jsonText, setJsonText] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [result, setResult] = useState<BulkImportResult | null>(null);
  const [resultMode, setResultMode] = useState<"validate" | "import" | null>(null);

  function handleFileUpload(e: ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (!file) return;

    const reader = new FileReader();
    reader.onload = (event) => {
      const text = event.target?.result as string;
      setJsonText(text);
      setResult(null);
      setError(null);
    };
    reader.readAsText(file);
  }

  function parseQuestions() {
    try {
      const parsed: unknown = JSON.parse(jsonText);
      if (Array.isArray(parsed)) return parsed as CreateQuestionPayload[];
      if (
        parsed &&
        typeof parsed === "object" &&
        "questions" in parsed &&
        Array.isArray((parsed as { questions: unknown }).questions)
      ) {
        return (parsed as { questions: CreateQuestionPayload[] }).questions;
      }
      throw new Error("JSON must be an array of questions or { \"questions\": [...] }.");
    } catch (err) {
      throw new Error(err instanceof SyntaxError ? "Invalid JSON format. Please check syntax." : (err as Error).message);
    }
  }

  async function handleRun(dryRun: boolean) {
    setError(null);
    setResult(null);
    setResultMode(null);

    let questionsList: CreateQuestionPayload[];
    try {
      questionsList = parseQuestions();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not parse questions JSON.");
      return;
    }

    if (questionsList.length === 0) {
      setError("Array contains no question items.");
      return;
    }

    setIsSubmitting(true);
    try {
      const response = await bulkImportAdminQuestions(questionsList, dryRun);
      setResult(response);
      setResultMode(dryRun ? "validate" : "import");
      if (!dryRun && response.imported > 0) onSuccess();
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
    setResultMode(null);
    onClose();
  }

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && handleClose()}>
      <DialogContent className="max-h-[90vh] max-w-3xl overflow-y-auto">
        <DialogHeader>
          <DialogTitle className="font-serif text-2xl font-normal">
            Bulk import questions
          </DialogTitle>
          <DialogDescription className="text-sm text-muted-foreground">
            Validate the file first, then import the rows that pass. Nothing is saved during a dry run.
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 pt-2">
          <div className="flex flex-wrap items-center gap-3">
            <label className="cursor-pointer">
              <Button variant="outline" size="sm" asChild>
                <span>
                  <UploadSimple weight="bold" className="mr-1.5 size-4" />
                  Upload JSON file
                </span>
              </Button>
              <input type="file" accept=".json,application/json" className="sr-only" onChange={handleFileUpload} aria-label="Upload JSON file" />
            </label>
            <Button variant="ghost" size="sm" onClick={() => setJsonText(EXAMPLE_JSON)}>
              Load example
            </Button>
            <span className="text-xs text-muted-foreground">
              Supports MCQ, Coding, and Interview prompts
            </span>
          </div>

          <div>
            <label htmlFor="bulk-import-json" className="mb-2 block font-mono text-[10px] uppercase text-muted-foreground">
              Questions JSON
            </label>
            <textarea
              id="bulk-import-json"
              value={jsonText}
              onChange={(e) => {
                setJsonText(e.target.value);
                setResult(null);
                setError(null);
              }}
              placeholder="Paste a JSON array here, or load the example above."
              className="h-56 w-full rounded-md border border-border bg-muted/20 p-3 font-mono text-xs focus:outline-none focus:ring-1 focus:ring-primary"
            />
          </div>

          {error && (
            <div className="flex items-start gap-2 rounded-md bg-danger-bg p-3 text-xs text-danger" role="alert">
              <WarningCircle weight="bold" className="mt-0.5 size-4 shrink-0" />
              <span>{error}</span>
            </div>
          )}

          {result && (
            <div className="space-y-3 rounded-md border border-border bg-card p-3 text-xs" role="status">
              <div className="flex items-center gap-2 font-medium">
                <CheckCircle weight="bold" className="size-5 text-success" />
                <span>
                  {resultMode === "validate" ? "Dry run complete" : "Import complete"}: {result.imported} question{result.imported === 1 ? "" : "s"} can be imported
                  {resultMode === "import" ? "" : " in this file"}.
                </span>
              </div>

              {result.failed.length > 0 ? (
                <div>
                  <p className="font-medium text-danger">Failed rows ({result.failed.length})</p>
                  <div className="mt-1 max-h-44 overflow-y-auto rounded-md border border-border">
                    <table className="w-full border-collapse text-left">
                      <thead className="sticky top-0 bg-muted">
                        <tr><th className="px-2 py-1">Row</th><th className="px-2 py-1">Reason</th></tr>
                      </thead>
                      <tbody>
                        {result.failed.map((fail) => (
                          <tr key={fail.index} className="border-t border-border">
                            <td className="px-2 py-1 font-mono">#{fail.index + 1}</td>
                            <td className="px-2 py-1 text-danger">{fail.reason}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              ) : (
                <p className="text-success">No validation errors. This file is ready to import.</p>
              )}
            </div>
          )}

          <div className="flex flex-wrap justify-end gap-2 pt-2">
            <Button variant="outline" onClick={handleClose} disabled={isSubmitting}>
              {result ? "Done" : "Cancel"}
            </Button>
            <Button variant="outline" onClick={() => handleRun(true)} disabled={isSubmitting || !jsonText.trim()}>
              {isSubmitting ? "Checking..." : "Dry run"}
            </Button>
            <Button onClick={() => handleRun(false)} disabled={isSubmitting || !jsonText.trim()}>
              {isSubmitting ? "Importing..." : "Import questions"}
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
}
