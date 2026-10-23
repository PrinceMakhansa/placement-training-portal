import { useState, useMemo } from "react";
import CodeMirror from "@uiw/react-codemirror";
import { python } from "@codemirror/lang-python";
import { javascript } from "@codemirror/lang-javascript";
import { cpp } from "@codemirror/lang-cpp";
import { java } from "@codemirror/lang-java";
import { Play, SpinnerGap, ArrowCounterClockwise } from "@phosphor-icons/react";
import { Button } from "@/shared/ui/button";
import type { SanitizedQuestion, TestCaseExecution } from "../runner-types";
import { useTestRunnerStore } from "../runner-store";

const LANGUAGE_TEMPLATES: Record<string, string> = {
  python: `import sys\n\ndef solution():\n    # Read input from stdin\n    # input_data = sys.stdin.read().split()\n    pass\n\nif __name__ == '__main__':\n    solution()\n`,
  javascript: `const fs = require('fs');\n\nfunction solution() {\n    const input = fs.readFileSync(0, 'utf-8').trim();\n    // Write your code here\n}\n\nsolution();\n`,
  cpp: `#include <iostream>\nusing namespace std;\n\nint main() {\n    // Write your code here\n    return 0;\n}\n`,
  java: `import java.util.*;\n\npublic class Main {\n    public static void main(String[] args) {\n        Scanner sc = new Scanner(System.in);\n        // Write your code here\n    }\n}\n`,
};

export function CodingWorkspace({ question }: { question: SanitizedQuestion }) {
  const { answers, updateCode, changeLanguage, executeSampleCases, isRunningSamples, sampleResults } =
    useTestRunnerStore();

  const currentAnswer = answers[question.id];
  const language = currentAnswer?.language ?? question.language ?? "python";
  const code = currentAnswer?.code ?? question.starterCode ?? LANGUAGE_TEMPLATES[language] ?? "";

  const [activeConsoleTab, setActiveConsoleTab] = useState<"results" | "raw">("results");
  const testResults: TestCaseExecution[] = sampleResults[question.id] ?? [];

  const editorExtensions = useMemo(() => {
    switch (language) {
      case "python":
        return [python()];
      case "javascript":
        return [javascript()];
      case "cpp":
      case "c++":
        return [cpp()];
      case "java":
        return [java()];
      default:
        return [python()];
    }
  }, [language]);

  const handleReset = () => {
    if (window.confirm("Reset editor to default starter template?")) {
      const template = question.starterCode || LANGUAGE_TEMPLATES[language] || "";
      updateCode(question.id, template, language);
    }
  };

  const handleRunSamples = async () => {
    try {
      await executeSampleCases(question.id);
      setActiveConsoleTab("results");
    } catch {
      // Error handled in store
    }
  };

  return (
    <div className="grid flex-1 grid-cols-1 overflow-hidden lg:grid-cols-2">
      {/* Problem Statement Pane */}
      <div className="flex flex-col overflow-y-auto border-r border-border bg-card p-6">
        <h2 className="mb-2 font-serif text-xl text-foreground">{question.title}</h2>
        <div className="prose prose-sm max-w-none text-muted-foreground whitespace-pre-wrap leading-relaxed">
          {question.statement}
        </div>

        {question.sampleTestCases && question.sampleTestCases.length > 0 && (
          <div className="mt-8">
            <h3 className="mb-3 font-mono text-xs font-semibold uppercase tracking-wider text-muted-foreground">
              Sample Test Cases
            </h3>
            <div className="overflow-hidden rounded-md border border-border">
              <table className="w-full border-collapse font-mono text-xs">
                <thead>
                  <tr className="border-b border-border bg-muted/30 text-left text-muted-foreground">
                    <th className="p-2.5 font-medium">Input</th>
                    <th className="p-2.5 font-medium">Expected Output</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border">
                  {question.sampleTestCases.map((tc, idx) => (
                    <tr key={idx} className="hover:bg-muted/10">
                      <td className="p-2.5 align-top whitespace-pre-wrap">{tc.input}</td>
                      <td className="p-2.5 align-top whitespace-pre-wrap font-medium text-foreground">
                        {tc.expectedOutput}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>

      {/* Editor & Console Pane */}
      <div className="flex flex-col overflow-hidden bg-background">
        {/* Editor Toolbar */}
        <div className="flex h-10 shrink-0 items-center justify-between border-b border-border bg-card px-4">
          <div className="flex items-center gap-2">
            <span className="font-mono text-xs text-muted-foreground">Language:</span>
            <select
              value={language}
              onChange={(e) => changeLanguage(question.id, e.target.value)}
              className="rounded border border-border bg-background px-2 py-1 font-mono text-xs text-foreground focus:outline-none focus:ring-1 focus:ring-foreground"
            >
              <option value="python">Python 3</option>
              <option value="javascript">JavaScript (Node)</option>
              <option value="cpp">C++ (GCC)</option>
              <option value="java">Java (OpenJDK)</option>
            </select>
          </div>
          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={handleReset}
            className="h-7 gap-1 px-2 font-mono text-xs text-muted-foreground hover:text-foreground"
          >
            <ArrowCounterClockwise className="size-3.5" />
            Reset
          </Button>
        </div>

        {/* CodeMirror Editor Area */}
        <div className="flex-1 overflow-auto bg-card">
          <CodeMirror
            value={code}
            height="100%"
            extensions={editorExtensions}
            theme="light"
            onChange={(val) => updateCode(question.id, val, language)}
            className="font-mono text-xs"
          />
        </div>

        {/* Bottom Console Panel */}
        <div className="flex h-48 shrink-0 flex-col border-t border-border bg-card">
          <div className="flex h-9 shrink-0 items-center justify-between border-b border-border px-4">
            <div className="flex gap-4">
              <button
                type="button"
                onClick={() => setActiveConsoleTab("results")}
                className={`font-mono text-xs font-medium pb-1 border-b-2 transition-colors ${
                  activeConsoleTab === "results"
                    ? "border-foreground text-foreground"
                    : "border-transparent text-muted-foreground hover:text-foreground"
                }`}
              >
                Sample Results {testResults.length > 0 && `(${testResults.length})`}
              </button>
              <button
                type="button"
                onClick={() => setActiveConsoleTab("raw")}
                className={`font-mono text-xs font-medium pb-1 border-b-2 transition-colors ${
                  activeConsoleTab === "raw"
                    ? "border-foreground text-foreground"
                    : "border-transparent text-muted-foreground hover:text-foreground"
                }`}
              >
                Output &amp; Logs
              </button>
            </div>
            <Button
              type="button"
              size="sm"
              onClick={handleRunSamples}
              disabled={isRunningSamples}
              className="h-7 gap-1.5 px-3 font-mono text-xs"
            >
              {isRunningSamples ? (
                <>
                  <SpinnerGap className="size-3.5 animate-spin" />
                  Running...
                </>
              ) : (
                <>
                  <Play weight="bold" className="size-3" />
                  Run Samples
                </>
              )}
            </Button>
          </div>

          <div className="flex-1 overflow-y-auto p-4 font-mono text-xs">
            {activeConsoleTab === "results" ? (
              testResults.length === 0 ? (
                <p className="text-muted-foreground">
                  Click &ldquo;Run Samples&rdquo; to test your code against visible sample test cases.
                </p>
              ) : (
                <div className="space-y-3">
                  {testResults.map((tr) => (
                    <div key={tr.caseIndex} className="rounded border border-border p-2.5">
                      <div className="mb-1.5 flex items-center justify-between">
                        <span className="font-semibold text-foreground">Case #{tr.caseIndex + 1}</span>
                        <span
                          className={`rounded px-1.5 py-0.5 text-[10px] font-bold uppercase tracking-wider ${
                            tr.passed ? "bg-green-100 text-green-800" : "bg-red-100 text-red-800"
                          }`}
                        >
                          {tr.passed ? "Passed" : "Failed"}
                        </span>
                      </div>
                      <div className="space-y-1 text-muted-foreground">
                        <div>
                          Input: <span className="text-foreground">{tr.input}</span>
                        </div>
                        <div>
                          Expected: <span className="text-foreground">{tr.expectedOutput}</span>
                        </div>
                        <div>
                          Output:{" "}
                          <span className={tr.passed ? "text-foreground" : "text-danger"}>
                            {tr.actualOutput || "(empty)"}
                          </span>
                        </div>
                        {tr.error && <div className="mt-1 text-danger font-medium">{tr.error}</div>}
                      </div>
                    </div>
                  ))}
                </div>
              )
            ) : (
              <pre className="whitespace-pre-wrap text-muted-foreground">
                {testResults.find((r) => r.error)?.error ||
                  (testResults.length > 0 ? "Execution completed cleanly without errors." : "No logs available.")}
              </pre>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
