import { Link } from "react-router-dom";
import { ArrowLeft, Flame } from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { DailyChallengeCard } from "../components/DailyChallengeCard";

export function DailyChallengePage() {
  return (
    <AppShell className="max-w-[760px]">
      <Link
        to="/"
        className="mb-8 inline-flex items-center gap-1.5 font-mono text-[11px] uppercase tracking-[0.1em] text-muted-foreground transition-colors hover:text-foreground"
      >
        <ArrowLeft weight="bold" className="size-3.5" />
        Home
      </Link>

      <p className="flex items-center gap-2 font-mono text-[11px] uppercase tracking-[0.12em] text-muted-foreground">
        <Flame weight="bold" className="size-3.5 text-warning" />
        Compete · daily challenge
      </p>
      <h1 className="mt-2 font-serif text-3xl leading-tight tracking-[-0.02em] text-foreground sm:text-4xl">
        One question, once a day
      </h1>
      <p className="mt-3 max-w-xl text-sm leading-relaxed text-muted-foreground">
        Everyone gets the same question for the UTC date. Answer it before midnight to keep the
        flame alive — right or wrong, showing up is what the streak measures.
      </p>

      <div className="mt-8">
        <DailyChallengeCard />
      </div>
    </AppShell>
  );
}
