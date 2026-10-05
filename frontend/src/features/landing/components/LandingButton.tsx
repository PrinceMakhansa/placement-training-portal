import type { ReactNode } from "react";
import { Button } from "@/shared/ui/button";
import { cn } from "@/shared/lib/utils";

type LandingButtonProps = {
  href: string;
  quiet?: boolean;
  className?: string;
  children: ReactNode;
};

export function LandingButton({
  href,
  quiet,
  className,
  children,
}: LandingButtonProps) {
  return (
    <Button
      asChild
      variant={quiet ? "outline" : "default"}
      className={cn(
        "h-auto rounded-[5px] px-5 py-3 text-[14.5px] font-medium active:scale-[0.98]",
        quiet
          ? "border-border bg-transparent text-foreground shadow-none hover:bg-card"
          : "bg-primary text-primary-foreground hover:bg-primary-hover",
        className,
      )}
    >
      <a href={href}>{children}</a>
    </Button>
  );
}
