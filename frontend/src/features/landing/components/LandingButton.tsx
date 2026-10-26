import type { ReactNode } from "react";
import { Button } from "@/shared/ui/button";
import { cn } from "@/shared/lib/utils";

type LandingButtonProps = {
  href?: string;
  onClick?: () => void;
  quiet?: boolean;
  inverse?: boolean;
  className?: string;
  children: ReactNode;
};

export function LandingButton({
  href,
  onClick,
  quiet,
  inverse,
  className,
  children,
}: LandingButtonProps) {
  const styles = cn(
    "h-auto rounded-lg px-6 py-[15px] text-[16px] font-medium",
    inverse && "bg-white text-primary hover:bg-[#F1F3F8]",
    !inverse &&
      (quiet
        ? "border border-[#CFD1CA] bg-transparent text-foreground hover:bg-secondary"
        : "bg-primary text-primary-foreground hover:bg-primary-hover"),
    className,
  );

  if (onClick || !href) {
    return (
      <Button type="button" onClick={onClick} variant="ghost" className={styles}>
        {children}
      </Button>
    );
  }

  return (
    <Button asChild variant="ghost" className={styles}>
      <a href={href}>{children}</a>
    </Button>
  );
}
