import { Reveal } from "@/shared/motion/Reveal";
import { SectionHead } from "@/features/landing/components/SectionHead";

export function HowItWorks() {
  return (
    <section id="how" className="mx-auto w-full max-w-[1120px] px-6 py-10">
      <SectionHead
        title="Three steps, then done."
        body="No signup funnel. You're practicing in under a minute."
      />
      <Reveal
        index={1}
        className="overflow-hidden rounded-lg border border-border bg-card"
      >
        <div className="grid grid-cols-3 max-[940px]:grid-cols-1">
          <div className="border-r border-border p-8 px-7 last:border-r-0 max-[940px]:border-r-0 max-[940px]:border-b max-[940px]:last:border-b-0">
            <div className="mb-[18px] flex items-center gap-2.5 font-mono text-[11px] uppercase tracking-[0.1em] text-muted-foreground">
              01
              <span className="h-px flex-1 bg-border" />
            </div>
            <h3 className="mb-2 text-base font-semibold tracking-[-0.01em] text-foreground">
              Pick a nickname
            </h3>
            <p className="text-[13.5px] leading-[1.65] text-muted-foreground">
              No email, no password. Your session token lives in{" "}
              <code className="rounded-sm border border-border bg-background px-[5px] py-[2px] font-mono text-xs">
                localStorage
              </code>
              . Come back any time — your progress is still there.
            </p>
          </div>
          <div className="border-r border-border p-8 px-7 last:border-r-0 max-[940px]:border-r-0 max-[940px]:border-b max-[940px]:last:border-b-0">
            <div className="mb-[18px] flex items-center gap-2.5 font-mono text-[11px] uppercase tracking-[0.1em] text-muted-foreground">
              02
              <span className="h-px flex-1 bg-border" />
            </div>
            <h3 className="mb-2 text-base font-semibold tracking-[-0.01em] text-foreground">
              Choose your test
            </h3>
            <p className="text-[13.5px] leading-[1.65] text-muted-foreground">
              Configure topics, difficulty, question count and time limit. Or just
              hit the daily question — one MCQ, two minutes, done.
            </p>
          </div>
          <div className="border-r border-border p-8 px-7 last:border-r-0 max-[940px]:border-r-0 max-[940px]:border-b max-[940px]:last:border-b-0">
            <div className="mb-[18px] flex items-center gap-2.5 font-mono text-[11px] uppercase tracking-[0.1em] text-muted-foreground">
              03
              <span className="h-px flex-1 bg-border" />
            </div>
            <h3 className="mb-2 text-base font-semibold tracking-[-0.01em] text-foreground">
              Submit and see where you land
            </h3>
            <p className="text-[13.5px] leading-[1.65] text-muted-foreground">
              Your score is computed the moment you submit. The leaderboard updates
              live and you get a full answer review with explanations.
            </p>
          </div>
        </div>
      </Reveal>
    </section>
  );
}
