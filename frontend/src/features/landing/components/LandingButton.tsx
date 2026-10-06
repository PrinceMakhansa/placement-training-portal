import type { ReactNode } from "react";
import { Button } from "@/shared/ui/button";
import { cn } from "@/shared/lib/utils";

type LandingButtonProps = {
  href?: string;
  onClick?: () => void;
  quiet?: boolean;
  className?: string;
  children: ReactNode;
};

export function LandingButton({
  href,
  onClick,
  quiet,
  className,
  children,
}: LandingButtonProps) {
  if (onClick || !href) {
    return (
      <Button
        type="button"
        onClick={onClick}
        variant={quiet ? "outline" : "default"}
        className={cn(
          "h-auto px-5 py-3 text-[14.5px] font-medium",
          quiet
            ? "border-border bg-transparent text-foreground shadow-none hover:bg-card"
            : "bg-primary text-primary-foreground",
          className,
        )}
      >
        {children}
      </Button>
    );
  }

  return (
    <Button
      asChild
      variant={quiet ? "outline" : "default"}
      className={cn(
        "h-auto px-5 py-3 text-[14.5px] font-medium",
        quiet
          ? "border-border bg-transparent text-foreground shadow-none hover:bg-card"
          : "bg-primary text-primary-foreground",
        className,
      )}
    >
      <a href={href}>{children}</a>
    </Button>
  );
}
