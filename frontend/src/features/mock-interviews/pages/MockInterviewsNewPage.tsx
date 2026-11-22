import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { ArrowRight, CaretRight, MicrophoneStage } from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { PageHeader } from "@/shared/layout/PageHeader";
import { Reveal } from "@/shared/motion/Reveal";
import { Button } from "@/shared/ui/button";
import { cn } from "@/shared/lib/utils";
import { toApiError } from "@/shared/api/errors";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { AuthRequiredGate } from "@/features/session/components/AuthRequiredGate";
import { createMockInterview } from "../api";

const TOPICS = [
  { value: "interview-prep", label: "Behavioural", hint: "Tell me about yourself, conflict, failure" },
  { value: "system-design", label: "System design", hint: "Architectures, trade-offs, scale" },
  { value: "dsa", label: "DSA talking track", hint: "Explain structures and algorithms out loud" },
];

export function MockInterviewsNewPage() {
  const navigate = useNavigate();
  const token = useSessionStore((state) => state.token);
  const [topics, setTopics] = useState<string[]>(["interview-prep"]);
  const [questionCount, setQuestionCount] = useState(5);
  const [isStarting, setIsStarting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (!token) {
    return (
      <AuthRequiredGate
        title="Pick a nickname to practice"
        description="Choose a guest nickname or sign in to start a self-evaluated interview round."
      />
    );
  }

  function toggleTopic(value: string) {
    setTopics((current) =>
      current.includes(value)
        ? current.filter((topic) => topic !== value)
        : current.length < 3
          ? [...current, value]
          : current
    );
  }

  async function handleStart() {
    setIsStarting(true);
    setError(null);
    try {
      const session = await createMockInterview(topics, questionCount);
      navigate(`/mock-interviews/${session.id}`);
    } catch (err: unknown) {
      setError(toApiError(err).message);
    } finally {
      setIsStarting(false);
    }
  }

  return (
    <AppShell className="max-w-[920px] py-14 space-y-10">
      <PageHeader
        kicker="Interviews"
        title="Set up a practice round"
        description="Pick your topics and a length. Prompts appear one at a time with a rubric you score yourself against."
        actions={
          <Button asChild variant="outline" size="sm">
            <Link to="/me/mock-interviews">My sessions</Link>
          </Button>
        }
      />

      <Reveal>
        <section className="rounded-xl border border-border bg-card p-6 sm:p-8">
          <div className="space-y-2">
            <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
              Topics · choose 1 to 3
            </p>
            <div className="grid gap-3 sm:grid-cols-3">
              {TOPICS.map((topic) => {
                const selected = topics.includes(topic.value);
                return (
                  <button
                    key={topic.value}
                    type="button"
                    onClick={() => toggleTopic(topic.value)}
                    aria-pressed={selected}
                    className={cn(
                      "rounded-xl border p-4 text-left transition-colors",
                      selected
                        ? "border-primary bg-primary/5"
                        : "border-border bg-card hover:bg-secondary"
                    )}
                  >
                    <span
                      className={cn(
                        "flex size-4 items-center justify-center rounded border",
                        selected ? "border-primary bg-primary text-primary-foreground" : "border-border"
                      )}
                    >
                      {selected ? <span className="size-1.5 rounded-full bg-current" /> : null}
                    </span>
                    <span className="mt-3 block font-medium text-foreground">{topic.label}</span>
                    <span className="mt-1 block text-xs leading-relaxed text-muted-foreground">
                      {topic.hint}
                    </span>
                  </button>
                );
              })}
            </div>
          </div>

          <div className="mt-8 space-y-3 border-t border-border pt-6">
            <div className="flex items-baseline justify-between">
              <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
                Questions
              </p>
              <p className="font-mono text-lg text-primary">{questionCount}</p>
            </div>
            <input
              type="range"
              min={3}
              max={10}
              value={questionCount}
              onChange={(event) => setQuestionCount(Number(event.target.value))}
              className="w-full accent-primary"
              aria-label="Number of questions"
            />
            <p className="text-xs text-muted-foreground">Between 3 and 10 prompts per round.</p>
          </div>

          {error ? <p className="mt-6 text-sm text-danger">{error}</p> : null}

          <div className="mt-8 flex flex-wrap items-center gap-3 border-t border-border pt-6">
            <Button onClick={handleStart} disabled={isStarting || topics.length === 0}>
              <MicrophoneStage /> {isStarting ? "Starting…" : "Start round"}
              <CaretRight />
            </Button>
            <p className="text-xs text-muted-foreground">
              No server-side grading — this is self-assessment by design.
            </p>
          </div>
        </section>
      </Reveal>

      <Reveal>
        <Link
          to="/questions"
          className="inline-flex items-center gap-2 font-mono text-[11px] uppercase tracking-[0.08em] text-primary"
        >
          Browse the question bank instead <ArrowRight className="size-3.5" />
        </Link>
      </Reveal>
    </AppShell>
  );
}
