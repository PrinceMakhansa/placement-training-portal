import { Link } from "react-router-dom";
import { Check } from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";

function SessionArea() {
  return (
    <div data-session-area className="flex items-center gap-4">
      <span className="font-mono text-xs uppercase tracking-[0.08em] text-muted-foreground">
        guest
      </span>
    </div>
  );
}

type NavbarProps = {
  className?: string;
};

export function Navbar({ className }: NavbarProps) {
  return (
    <header
      className={cn(
        "sticky top-0 z-50 h-[68px] border-b border-border bg-background",
        className,
      )}
    >
      <div className="mx-auto flex h-full w-full max-w-[1120px] items-center justify-between px-6">
        <Link
          to="/"
          className="flex items-center gap-2.5 text-[17px] font-semibold tracking-[-0.01em] text-foreground"
        >
          <span className="grid size-[26px] place-items-center rounded-md bg-foreground text-background">
            <Check weight="bold" className="size-[15px]" />
          </span>
          PlacePrep
        </Link>
        <SessionArea />
      </div>
    </header>
  );
}
