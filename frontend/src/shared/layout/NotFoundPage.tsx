import { Link } from "react-router-dom";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";

export function NotFoundPage() {
  return (
    <AppShell>
      <div className="max-w-[52ch]">
        <p className="font-mono text-xs uppercase tracking-[0.12em] text-muted-foreground">
          404
        </p>
        <h1 className="mt-4 font-serif text-4xl leading-[1.08] tracking-[-0.02em] text-foreground">
          This page went missing.
        </h1>
        <p className="mt-4 text-base text-muted-foreground">
          The page you are looking for does not exist or has moved.
        </p>
        <div className="mt-8">
          <Button asChild>
            <Link to="/">Back home</Link>
          </Button>
        </div>
      </div>
    </AppShell>
  );
}
