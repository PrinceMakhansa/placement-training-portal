import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { ArrowRight } from "@phosphor-icons/react";
import { Reveal } from "@/shared/motion/Reveal";
import { fetchMyAttempts } from "@/features/results/api";
import type { AttemptHistoryItem } from "@/features/results/types";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

const QUICK_LINKS = [
  { to: "/questions", label: "Question bank", note: "Browse by topic and difficulty" },
  { to: "/tests/new", label: "Test studio", note: "Set the clock and start a mock" },
  { to: "/daily", label: "Daily challenge", note: "One question, keep the streak" },
  { to: "/leaderboard", label: "Leaderboard", note: "See where you stand, live" },
  { to: "/mock-interviews", label: "Mock interviews", note: "Talk through a prompt, self-rate it" },
  { to: "/resources", label: "Resource library", note: "Notes and links worth keeping" },
  { to: "/contribute", label: "Contribute", note: "Suggest a question for the bank" },
  { to: "/dashboard", label: "Dashboard", note: "Scores, accuracy and trends" },
];

export function HomeStrip() {
  const token = useSessionStore((state) => state.token);
  const [active, setActive] = useState<AttemptHistoryItem | null>(null);
  const [isLoading, setIsLoading] = useState(false);

  useEffect(() => {
    if (!token) {
      setActive(null);
      return;
    }

    let cancelled = false;
    setIsLoading(true);

    fetchMyAttempts(1, 30)
      .then((response) => {
        if (cancelled) return;
        setActive(
          response.items.find((attempt) => attempt.status === "in-progress") ?? null,
        );
      })
      .catch(() => {
        if (!cancelled) setActive(null);
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [token]);

  return (
    <section
      aria-labelledby="home-strip-title"
      className="mx-auto w-full max-w-[1200px] border-t border-foreground px-5 py-16 sm:px-8 sm:py-20"
    >
      <Reveal>
        <p className="font-mono text-[13px] text-primary">Your next step</p>
        <h2
          id="home-strip-title"
          className="mt-3 max-w-[22ch] font-serif text-[clamp(36px,4.6vw,58px)] font-normal leading-[1.04] tracking-[-0.025em] text-foreground"
        >
          Pick up where you left off
        </h2>
      </Reveal>

      <Reveal index={1}>
        <div className="mt-8 grid gap-6 border-y border-border py-6 sm:grid-cols-[minmax(0,1fr)_minmax(0,1.4fr)] sm:gap-12">
          <div className="border-border sm:border-r sm:pr-12">
            <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
              Active test
            </p>
            {isLoading ? (
              <p className="mt-4 text-[15px] text-body">Checking for an open attempt…</p>
            ) : active ? (
              <div className="mt-3">
                <p className="font-serif text-[26px] leading-tight text-foreground">
                  {active.testTopics.length > 0 ? active.testTopics.join(" · ") : "Your test"}
                </p>
                <p className="mt-2 font-mono text-[11px] text-muted-foreground">
                  Attempt #{active.id} · {active.mode} mode · still in progress
                </p>
                <Link
                  to={`/tests/${active.testId}/run`}
                  className="mt-5 inline-flex items-center gap-2 rounded-lg bg-primary px-4 py-2.5 text-sm font-medium text-primary-foreground transition-colors hover:bg-primary-hover focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40"
                >
                  Resume test <ArrowRight weight="bold" className="size-4" aria-hidden />
                </Link>
              </div>
            ) : (
              <div className="mt-3">
                <p className="font-serif text-[26px] leading-tight text-foreground">
                  No test in progress
                </p>
                <p className="mt-2 max-w-[38ch] text-[15px] leading-[1.6] text-body">
                  {token
                    ? "Set a topic, a length and a time limit — the clock is server-authoritative, so a refresh buys nothing."
                    : "Choose a nickname first, then start a timed mock whenever you are ready."}
                </p>
                <Link
                  to="/tests/new"
                  className="mt-5 inline-flex items-center gap-2 rounded-lg border border-button-outline px-4 py-2.5 text-sm font-medium text-foreground transition-colors hover:bg-secondary focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40"
                >
                  Start a test <ArrowRight weight="bold" className="size-4" aria-hidden />
                </Link>
              </div>
            )}
          </div>

          <div>
            <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
              Everywhere else
            </p>
            <ul className="mt-3 grid gap-x-8 sm:grid-cols-2">
              {QUICK_LINKS.map((link) => (
                <li key={link.to} className="border-b border-inner-line">
                  <Link
                    to={link.to}
                    className="group flex items-baseline justify-between gap-3 py-3 transition-colors hover:text-primary focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40"
                  >
                    <span>
                      <span className="block text-[15px] font-medium text-foreground group-hover:text-primary">
                        {link.label}
                      </span>
                      <span className="mt-0.5 block text-[13px] text-muted-foreground">
                        {link.note}
                      </span>
                    </span>
                    <ArrowRight
                      weight="bold"
                      className="size-3.5 shrink-0 text-muted-foreground transition-transform group-hover:translate-x-0.5 group-hover:text-primary"
                      aria-hidden
                    />
                  </Link>
                </li>
              ))}
            </ul>
          </div>
        </div>
      </Reveal>
    </section>
  );
}
