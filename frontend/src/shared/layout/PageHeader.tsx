import type { ReactNode } from "react";
import { cn } from "@/shared/lib/utils";
import { Reveal } from "@/shared/motion/Reveal";

type PageHeaderProps = {
  kicker: string;
  title: string;
  description?: string;
  actions?: ReactNode;
  leading?: ReactNode;
  className?: string;
  titleClassName?: string;
};

export function PageHeader({
  kicker,
  title,
  description,
  actions,
  leading,
  className,
  titleClassName,
}: PageHeaderProps) {
  return (
    <div className={cn("border-t border-foreground pt-5", className)}>
      {leading}
      <div className="flex flex-col gap-5 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <Reveal>
            <p className="font-mono text-[13px] text-primary">{kicker}</p>
          </Reveal>
          <Reveal index={1}>
            <h1
              className={cn(
                "mt-3 max-w-[20ch] font-serif text-[clamp(42px,5.6vw,68px)] font-normal leading-[1.02] tracking-[-0.025em] text-foreground",
                titleClassName,
              )}
            >
              {title}
            </h1>
          </Reveal>
          {description ? (
            <Reveal index={2}>
              <p className="mt-4 max-w-[62ch] text-[16.5px] leading-[1.6] text-body">
                {description}
              </p>
            </Reveal>
          ) : null}
        </div>
        {actions ? (
          <Reveal index={1} className="flex shrink-0 flex-wrap items-center gap-2.5">
            {actions}
          </Reveal>
        ) : null}
      </div>
    </div>
  );
}
