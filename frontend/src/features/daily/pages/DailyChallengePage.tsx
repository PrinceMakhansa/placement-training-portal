import { Link } from "react-router-dom";
import { ArrowLeft, CalendarBlank, CheckCircle, Clock, Fire, UsersThree } from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { DailyChallengeCard } from "../components/DailyChallengeCard";

const RULES = [
  { icon: UsersThree, title: "Same for everyone", body: "The entire campus sees the same question for the UTC day." },
  { icon: CheckCircle, title: "Showing up counts", body: "Right or wrong, answering the question keeps the streak alive." },
  { icon: Clock, title: "One shot today", body: "Answer once, see the result and explanation, then come back tomorrow." },
];

export function DailyChallengePage() {
  return (
    <AppShell className="max-w-[1180px] py-8 sm:py-12">
      <Link
        to="/"
        className="inline-flex items-center gap-1.5 font-mono text-[11px] uppercase text-muted-foreground transition-colors hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
      >
        <ArrowLeft weight="bold" className="size-3.5" aria-hidden />
        Home
      </Link>

      <div className="mt-6 grid items-center gap-6 lg:grid-cols-[minmax(0,0.72fr)_minmax(0,1.28fr)] lg:gap-8">
        <section className="h-fit rounded-2xl border border-warning/25 bg-warning-bg/30 p-5 sm:p-6">
          <span className="flex size-10 items-center justify-center rounded-xl bg-warning-bg text-warning">
            <Fire weight="bold" className="size-5" aria-hidden />
          </span>
          <p className="mt-5 font-mono text-[10px] uppercase text-warning">Daily ritual</p>
          <h1 className="mt-2 max-w-sm font-serif text-3xl leading-[1.02] tracking-[-0.02em] text-foreground sm:text-4xl">
            One question. One streak. Zero panic.
          </h1>
          <p className="mt-3 max-w-md text-[13px] leading-relaxed text-muted-foreground">
            A tiny daily practice for the whole campus: one question, thirty seconds, same UTC day.
            No need to clear your schedule.
          </p>

          <div className="mt-6 flex items-center gap-2 border-y border-warning/20 py-3 font-mono text-[10px] uppercase text-muted-foreground">
            <CalendarBlank weight="bold" className="size-4 text-warning" aria-hidden />
            Resets at midnight UTC
          </div>

          <div className="mt-5 space-y-3">
            {RULES.map((rule) => (
              <div key={rule.title} className="flex items-start gap-3">
                <rule.icon className="mt-0.5 size-5 shrink-0 text-warning" aria-hidden />
                <div>
                  <p className="text-[13px] font-semibold text-foreground">{rule.title}</p>
                  <p className="mt-0.5 text-[11px] leading-relaxed text-muted-foreground">{rule.body}</p>
                </div>
              </div>
            ))}
          </div>
        </section>

        <section aria-label="Today's question">
          <DailyChallengeCard />
        </section>
      </div>
    </AppShell>
  );
}
