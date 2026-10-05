import { Reveal } from "@/shared/motion/Reveal";

type SectionHeadProps = {
  title: string;
  body?: string;
};

export function SectionHead({ title, body }: SectionHeadProps) {
  return (
    <Reveal
      index={0}
      className="mb-10 flex flex-wrap items-end justify-between gap-[30px]"
    >
      <h2 className="font-serif text-[clamp(28px,3vw,38px)] font-medium leading-[1.1] tracking-[-0.02em] text-foreground">
        {title}
      </h2>
      {body ? (
        <p className="max-w-[40ch] text-[15px] text-muted-foreground">{body}</p>
      ) : null}
    </Reveal>
  );
}
