import type { ReactNode } from "react";
import { cn } from "@/shared/lib/utils";

type AppShellProps = {
  className?: string;
  children: ReactNode;
};

export function AppShell({ className, children }: AppShellProps) {
  return (
    <div
      className={cn(
        "mx-auto w-full max-w-[1200px] px-5 py-14 sm:px-8",
        className,
      )}
    >
      {children}
    </div>
  );
}
