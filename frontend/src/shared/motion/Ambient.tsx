import { cn } from "@/shared/lib/utils";

type AmbientProps = {
  className?: string;
};

export function Ambient({ className }: AmbientProps) {
  return (
    <div
      aria-hidden="true"
      className={cn("ambient pointer-events-none fixed inset-0 -z-10", className)}
    />
  );
}
