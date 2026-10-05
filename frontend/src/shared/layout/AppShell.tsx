import type { ReactNode } from "react";
import { cn } from "@/shared/lib/utils";

type AppShellProps = {
  className?: string;
  children: ReactNode;
};

export function AppShell({ className, children }: AppShellProps) {
  return (
    <div className={cn("mx-auto w-full max-w-[1120px] px-6 py-16", className)}>
      {children}
    </div>
  );
}
