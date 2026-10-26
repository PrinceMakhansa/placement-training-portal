import { Reveal } from "@/shared/motion/Reveal";

const STEPS = [
  {
    number: "01",
    title: "Pick a nickname",
    body: "No email, no password. Your session token lives in localStorage. Come back any time — your progress is still there.",
  },
  {
    number: "02",
    title: "Choose your test",
    body: "Configure topics, difficulty, question count and time limit. Or just hit the daily question — one MCQ, two minutes, done.",
  },
  {
    number: "03",
    title: "Submit and see where you land",
    body: "Your score is computed the moment you submit. The leaderboard updates live and you get a full answer review with explanations.",
  },
];

export function HowItWorks() {
  return (
    <section id="how" className="border-t border-border">
      <div className="mx-auto flex w-full max-w-[1200px] flex-col gap-10 px-5 py-16 sm:px-8 lg:flex-row lg:gap-[72px] lg:py-24">
        <div className="max-w-[400px] flex-1">
          <Reveal>
            <p className="font-mono text-[13px] text-primary">How it works</p>
          </Reveal>
          <Reveal index={1}>
            <h2 className="mt-3 font-serif text-[clamp(38px,4.8vw,64px)] leading-none tracking-[-0.02em]">
              Three steps, then done.
            </h2>
          </Reveal>
          <Reveal index={2}>
            <p className="mt-4 text-[16.5px] leading-[1.6] text-body">
              No signup funnel. You're practicing in under a minute.
            </p>
          </Reveal>
        </div>

        <div className="min-w-0 flex-[2] border-t border-foreground">
          {STEPS.map((step, index) => (
            <Reveal
              key={step.number}
              index={index}
              className="border-b border-border"
            >
              <div className="flex gap-6 py-7">
                <span className="w-9 shrink-0 pt-2 font-mono text-[13px] text-primary">
                  {step.number}
                </span>
                <div>
                  <h3 className="font-serif text-[32px] leading-[1.1]">
                    {step.title}
                  </h3>
                  <p className="mt-2 max-w-[520px] text-[16.5px] leading-[1.6] text-body">
                    {step.body}
                  </p>
                </div>
              </div>
            </Reveal>
          ))}
        </div>
      </div>
    </section>
  );
}
