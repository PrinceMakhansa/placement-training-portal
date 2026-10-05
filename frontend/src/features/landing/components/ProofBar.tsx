import { Fragment } from "react";
import { Reveal } from "@/shared/motion/Reveal";

const CLAIMS = [
  { value: "8", label: "topics covered" },
  { value: "2", label: "question types" },
  { value: "3", label: "difficulty levels" },
  { value: "$0", label: "forever free" },
];

export function ProofBar() {
  return (
    <Reveal
      index={0}
      className="mx-auto flex w-full max-w-[1120px] flex-wrap items-center justify-center gap-10 border-y border-border px-6 py-[18px] max-[940px]:gap-6 max-[640px]:gap-4"
    >
      {CLAIMS.map((claim, index) => (
        <Fragment key={claim.label}>
          {index > 0 ? (
            <span
              aria-hidden
              className="h-7 w-px bg-border max-[940px]:hidden"
            />
          ) : null}
          <div className="flex items-baseline gap-2">
            <span className="font-mono text-[22px] font-medium tracking-[-0.02em] text-foreground">
              {claim.value}
            </span>
            <span className="text-[13px] text-muted-foreground">
              {claim.label}
            </span>
          </div>
        </Fragment>
      ))}
    </Reveal>
  );
}
