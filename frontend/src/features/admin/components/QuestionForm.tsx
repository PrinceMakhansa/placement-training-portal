import { useState, type FormEvent } from "react";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import { Label } from "@/shared/ui/label";
import { ALL_TOPICS, TOPIC_LABEL } from "@/shared/lib/topics";
import type {
  AdminQuestion,
  CreateQuestionPayload,
} from "../types";
import type { CodingTestCase, QuestionType, QuestionDifficulty } from "@/features/questions/types";
import { Plus, Trash, WarningCircle } from "@phosphor-icons/react";

type QuestionFormProps = {
  initialData?: AdminQuestion | null;
  onSubmit: (payload: CreateQuestionPayload) => Promise<void>;
  onCancel: () => void;
  isSubmitting: boolean;
  /** Community submissions are always pending — hide the admin-only status control. */
  hideStatus?: boolean;
};

export function QuestionForm({
  initialData,
  onSubmit,
  onCancel,
  isSubmitting,
  hideStatus = false,
}: QuestionFormProps) {
  const [type, setType] = useState<QuestionType>(initialData?.type ?? "mcq");
  const [title, setTitle] = useState(initialData?.title ?? "");
  const [topic, setTopic] = useState(initialData?.topic ?? "quantitative");
  const [difficulty, setDifficulty] = useState<QuestionDifficulty>(
    initialData?.difficulty ?? "easy"
  );
  const [statement, setStatement] = useState(initialData?.statement ?? "");
  const [explanation, setExplanation] = useState(initialData?.explanation ?? "");
  const [status, setStatus] = useState(initialData?.status ?? "approved");

  // MCQ fields
  const [options, setOptions] = useState<string[]>(
    initialData?.options && initialData.options.length > 0
      ? [...initialData.options]
      : ["", "", "", ""]
  );
  const [correctOptionIndex, setCorrectOptionIndex] = useState<number>(
    initialData?.correctOptionIndex ?? 0
  );

  // Coding fields
  const [language, setLanguage] = useState(initialData?.language ?? "javascript");
  const [starterCode, setStarterCode] = useState(initialData?.starterCode ?? "");
  const [testCases, setTestCases] = useState<CodingTestCase[]>(
    initialData?.testCases && initialData.testCases.length > 0
      ? [...initialData.testCases]
      : [{ input: "", expectedOutput: "", isSample: true }]
  );

  // Interview prompt fields
  const [expectedPoints, setExpectedPoints] = useState<string[]>(
    initialData?.expectedPoints && initialData.expectedPoints.length > 0
      ? [...initialData.expectedPoints]
      : [""]
  );

  const [formError, setFormError] = useState<string | null>(null);

  // MCQ handlers
  function handleAddOption() {
    if (options.length < 5) {
      setOptions([...options, ""]);
    }
  }

  function handleRemoveOption(idx: number) {
    if (options.length > 2) {
      const next = options.filter((_, i) => i !== idx);
      setOptions(next);
      if (correctOptionIndex >= next.length) {
        setCorrectOptionIndex(0);
      }
    }
  }

  // Coding handlers
  function handleAddTestCase() {
    if (testCases.length < 10) {
      setTestCases([
        ...testCases,
        { input: "", expectedOutput: "", isSample: false },
      ]);
    }
  }

  function handleRemoveTestCase(idx: number) {
    if (testCases.length > 1) {
      setTestCases(testCases.filter((_, i) => i !== idx));
    }
  }

  // Interview prompt handlers
  function handleAddPoint() {
    if (expectedPoints.length < 8) {
      setExpectedPoints([...expectedPoints, ""]);
    }
  }

  function handleRemovePoint(idx: number) {
    if (expectedPoints.length > 1) {
      setExpectedPoints(expectedPoints.filter((_, i) => i !== idx));
    }
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setFormError(null);

    if (!title.trim()) {
      setFormError("Title is required.");
      return;
    }
    if (!statement.trim()) {
      setFormError("Question statement is required.");
      return;
    }

    const payload: CreateQuestionPayload = {
      title: title.trim(),
      type,
      topic,
      difficulty,
      statement: statement.trim(),
      explanation: explanation.trim() || null,
      status,
      source: initialData?.source ?? "admin",
    };

    if (type === "mcq") {
      const filteredOptions = options.map((o) => o.trim());
      if (filteredOptions.some((o) => !o)) {
        setFormError("All MCQ options must be non-empty.");
        return;
      }
      if (filteredOptions.length < 2 || filteredOptions.length > 5) {
        setFormError("MCQs must have between 2 and 5 options.");
        return;
      }
      payload.options = filteredOptions;
      payload.correctOptionIndex = correctOptionIndex;
    } else if (type === "coding") {
      if (!language.trim()) {
        setFormError("Coding language is required.");
        return;
      }
      if (testCases.length === 0) {
        setFormError("At least one test case is required.");
        return;
      }
      if (!testCases.some((tc) => tc.isSample)) {
        setFormError("At least one test case must be marked as a sample case.");
        return;
      }
      if (testCases.some((tc) => !tc.input.trim() || !tc.expectedOutput.trim())) {
        setFormError("All test cases must include input and expected output.");
        return;
      }
      payload.language = language.trim();
      payload.starterCode = starterCode.trim() || null;
      payload.testCases = testCases;
    } else if (type === "interview-prompt") {
      const filteredPoints = expectedPoints
        .map((p) => p.trim())
        .filter((p) => p.length > 0);
      if (filteredPoints.length === 0) {
        setFormError("At least one evaluation point is required.");
        return;
      }
      payload.expectedPoints = filteredPoints;
    }

    try {
      await onSubmit(payload);
    } catch (err: unknown) {
      setFormError(
        err instanceof Error ? err.message : "Failed to save question."
      );
    }
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-6">
      {formError && (
        <div className="flex items-start gap-2 rounded-md bg-destructive/10 p-3 text-xs text-destructive">
          <WarningCircle weight="bold" className="size-4 shrink-0 mt-0.5" />
          <span>{formError}</span>
        </div>
      )}

      {/* Basic metadata */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <div className="space-y-2 sm:col-span-2">
          <Label htmlFor="q-title">Question Title</Label>
          <Input
            id="q-title"
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            placeholder="e.g. Two Sum"
            required
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor="q-type">Question Type</Label>
          <select
            id="q-type"
            value={type}
            onChange={(e) => setType(e.target.value as QuestionType)}
            disabled={Boolean(initialData)}
            className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-primary"
          >
            <option value="mcq">Multiple Choice (MCQ)</option>
            <option value="coding">Coding Problem</option>
            <option value="interview-prompt">Interview Prompt</option>
          </select>
        </div>

        <div className="space-y-2">
          <Label htmlFor="q-topic">Topic</Label>
          <select
            id="q-topic"
            value={topic}
            onChange={(e) => setTopic(e.target.value)}
            className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-primary"
          >
            {ALL_TOPICS.map((t) => (
              <option key={t} value={t}>
                {TOPIC_LABEL[t]}
              </option>
            ))}
          </select>
        </div>

        <div className="space-y-2">
          <Label htmlFor="q-diff">Difficulty</Label>
          <select
            id="q-diff"
            value={difficulty}
            onChange={(e) => setDifficulty(e.target.value as QuestionDifficulty)}
            className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-primary"
          >
            <option value="easy">Easy</option>
            <option value="medium">Medium</option>
            <option value="hard">Hard</option>
          </select>
        </div>

        {!hideStatus ? (
          <div className="space-y-2">
            <Label htmlFor="q-status">Status</Label>
            <select
              id="q-status"
              value={status}
              onChange={(e) =>
                setStatus(e.target.value as "approved" | "pending" | "rejected")
              }
              className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-primary"
            >
              <option value="approved">Approved</option>
              <option value="pending">Pending</option>
              <option value="rejected">Rejected</option>
            </select>
          </div>
        ) : null}
      </div>

      <div className="space-y-2">
        <Label htmlFor="q-statement">Problem Statement / Prompt (Markdown)</Label>
        <textarea
          id="q-statement"
          rows={5}
          value={statement}
          onChange={(e) => setStatement(e.target.value)}
          placeholder="Describe the problem or question..."
          className="w-full rounded-md border border-border bg-background p-3 text-sm focus:outline-none focus:ring-1 focus:ring-primary"
          required
        />
      </div>

      {/* Polymorphic section for MCQ */}
      {type === "mcq" && (
        <div className="space-y-4 rounded-xl border border-border bg-card/40 p-4">
          <div className="flex items-center justify-between">
            <Label className="text-sm font-medium">MCQ Options (Select the correct one)</Label>
            {options.length < 5 && (
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={handleAddOption}
                className="h-7 text-xs"
              >
                <Plus weight="bold" className="mr-1 size-3" />
                Add Option
              </Button>
            )}
          </div>

          <div className="space-y-2">
            {options.map((opt, idx) => (
              <div key={idx} className="flex items-center gap-2">
                <input
                  type="radio"
                  name="correctOption"
                  checked={correctOptionIndex === idx}
                  onChange={() => setCorrectOptionIndex(idx)}
                  className="size-4 accent-primary cursor-pointer"
                  title="Mark as correct answer"
                />
                <span className="font-mono text-xs w-4">
                  {String.fromCharCode(65 + idx)}.
                </span>
                <Input
                  value={opt}
                  onChange={(e) => {
                    const next = [...options];
                    next[idx] = e.target.value;
                    setOptions(next);
                  }}
                  placeholder={`Option ${String.fromCharCode(65 + idx)}`}
                  className="flex-1"
                  required
                />
                {options.length > 2 && (
                  <Button
                    type="button"
                    variant="ghost"
                    size="sm"
                    onClick={() => handleRemoveOption(idx)}
                    className="h-8 w-8 p-0 text-muted-foreground hover:text-destructive"
                  >
                    <Trash weight="bold" className="size-4" />
                  </Button>
                )}
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Polymorphic section for Coding */}
      {type === "coding" && (
        <div className="space-y-4 rounded-xl border border-border bg-card/40 p-4">
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <div className="space-y-2">
              <Label htmlFor="q-lang">Programming Language</Label>
              <select
                id="q-lang"
                value={language}
                onChange={(e) => setLanguage(e.target.value)}
                className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-primary"
              >
                <option value="javascript">JavaScript</option>
                <option value="python">Python</option>
                <option value="cpp">C++</option>
                <option value="java">Java</option>
              </select>
            </div>
          </div>

          <div className="space-y-2">
            <Label htmlFor="q-starter">Starter Code (Optional)</Label>
            <textarea
              id="q-starter"
              rows={4}
              value={starterCode}
              onChange={(e) => setStarterCode(e.target.value)}
              placeholder="function solution(...) {\n  // your code\n}"
              className="w-full font-mono text-xs rounded-md border border-border bg-background p-3 focus:outline-none focus:ring-1 focus:ring-primary"
            />
          </div>

          <div className="space-y-3">
            <div className="flex items-center justify-between">
              <Label className="text-sm font-medium">Test Cases</Label>
              {testCases.length < 10 && (
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={handleAddTestCase}
                  className="h-7 text-xs"
                >
                  <Plus weight="bold" className="mr-1 size-3" />
                  Add Test Case
                </Button>
              )}
            </div>

            {testCases.map((tc, idx) => (
              <div
                key={idx}
                className="grid grid-cols-1 gap-2 rounded-lg border border-border bg-background p-3 sm:grid-cols-[1fr_1fr_auto_auto] sm:items-center"
              >
                <Input
                  value={tc.input}
                  onChange={(e) => {
                    const next = [...testCases];
                    next[idx].input = e.target.value;
                    setTestCases(next);
                  }}
                  placeholder="Input (stdin)"
                  required
                />
                <Input
                  value={tc.expectedOutput}
                  onChange={(e) => {
                    const next = [...testCases];
                    next[idx].expectedOutput = e.target.value;
                    setTestCases(next);
                  }}
                  placeholder="Expected Output (stdout)"
                  required
                />
                <label className="flex items-center gap-1.5 text-xs text-muted-foreground cursor-pointer px-1">
                  <input
                    type="checkbox"
                    checked={tc.isSample}
                    onChange={(e) => {
                      const next = [...testCases];
                      next[idx].isSample = e.target.checked;
                      setTestCases(next);
                    }}
                    className="accent-primary size-3.5"
                  />
                  <span>Sample</span>
                </label>
                {testCases.length > 1 && (
                  <Button
                    type="button"
                    variant="ghost"
                    size="sm"
                    onClick={() => handleRemoveTestCase(idx)}
                    className="h-8 w-8 p-0 text-muted-foreground hover:text-destructive"
                  >
                    <Trash weight="bold" className="size-4" />
                  </Button>
                )}
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Polymorphic section for Interview Prompt */}
      {type === "interview-prompt" && (
        <div className="space-y-4 rounded-xl border border-border bg-card/40 p-4">
          <div className="flex items-center justify-between">
            <Label className="text-sm font-medium">
              Expected Evaluation Points (Rubric Checklist)
            </Label>
            {expectedPoints.length < 8 && (
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={handleAddPoint}
                className="h-7 text-xs"
              >
                <Plus weight="bold" className="mr-1 size-3" />
                Add Point
              </Button>
            )}
          </div>

          <div className="space-y-2">
            {expectedPoints.map((pt, idx) => (
              <div key={idx} className="flex items-center gap-2">
                <span className="font-mono text-xs w-4">{idx + 1}.</span>
                <Input
                  value={pt}
                  onChange={(e) => {
                    const next = [...expectedPoints];
                    next[idx] = e.target.value;
                    setExpectedPoints(next);
                  }}
                  placeholder="e.g. Mentioned conflict resolution steps clearly"
                  className="flex-1"
                  required
                />
                {expectedPoints.length > 1 && (
                  <Button
                    type="button"
                    variant="ghost"
                    size="sm"
                    onClick={() => handleRemovePoint(idx)}
                    className="h-8 w-8 p-0 text-muted-foreground hover:text-destructive"
                  >
                    <Trash weight="bold" className="size-4" />
                  </Button>
                )}
              </div>
            ))}
          </div>
        </div>
      )}

      <div className="space-y-2">
        <Label htmlFor="q-explanation">Answer Explanation / Solution Notes (Optional)</Label>
        <textarea
          id="q-explanation"
          rows={3}
          value={explanation}
          onChange={(e) => setExplanation(e.target.value)}
          placeholder="Explanation displayed to student after submission..."
          className="w-full rounded-md border border-border bg-background p-3 text-sm focus:outline-none focus:ring-1 focus:ring-primary"
        />
      </div>

      <div className="flex items-center justify-end gap-3 pt-4 border-t border-border">
        <Button
          type="button"
          variant="outline"
          onClick={onCancel}
          disabled={isSubmitting}
        >
          Cancel
        </Button>
        <Button type="submit" disabled={isSubmitting}>
          {isSubmitting
            ? "Saving..."
            : initialData
            ? "Update Question"
            : "Create Question"}
        </Button>
      </div>
    </form>
  );
}
