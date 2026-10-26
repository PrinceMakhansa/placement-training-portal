import { Link } from "react-router-dom";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { Reveal } from "@/shared/motion/Reveal";

export function NotFoundPage() {
  return (
    <AppShell className="max-w-[1200px]">
      <Reveal className="border-t border-foreground pt-8">
        <p className="font-mono text-[13px] text-primary">404</p>
      </Reveal>
      <Reveal index={1}>
        <h1 className="mt-6 max-w-[15ch] font-serif text-[clamp(48px,8vw,96px)] leading-[0.98] tracking-[-0.025em] text-foreground">
          This page went <em>missing.</em>
        </h1>
      </Reveal>
      <Reveal index={2}>
        <p className="mt-6 max-w-[48ch] text-[17px] leading-[1.6] text-body">
          The page you are looking for does not exist or has moved. The question
          bank is still where you left it.
        </p>
      </Reveal>
      <Reveal index={3} className="mt-9">
        <Button asChild>
          <Link to="/">Back home</Link>
        </Button>
      </Reveal>
    </AppShell>
  );
}
