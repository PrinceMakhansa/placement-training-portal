import { AppShell } from "@/shared/layout/AppShell";
import { Reveal } from "@/shared/motion/Reveal";
import { Button } from "@/shared/ui/button";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

type PlaceholderPageProps = {
  kicker: string;
  title: string;
  body: string;
};

export function PlaceholderPage({ kicker, title, body }: PlaceholderPageProps) {
  const status = useSessionStore((state) => state.status);
  const openAuthDialog = useSessionStore((state) => state.openAuthDialog);

  return (
    <AppShell className="max-w-[1200px]">
      <Reveal className="border-t border-foreground pt-8">
        <p className="font-mono text-[13px] text-primary">{kicker}</p>
      </Reveal>
      <Reveal index={1}>
        <h1 className="mt-6 max-w-[18ch] font-serif text-[clamp(46px,7vw,86px)] leading-[0.98] tracking-[-0.025em] text-foreground">
          {title}
        </h1>
      </Reveal>
      <Reveal index={2}>
        <p className="mt-6 max-w-[54ch] text-[17px] leading-[1.6] text-body">
          {body}
        </p>
      </Reveal>

      {status !== "authenticated" && (
        <Reveal index={3} className="mt-8">
          <div className="max-w-md rounded-xl border border-primary/20 bg-primary/5 p-5">
            <p className="text-sm font-medium text-foreground">Permanent Account Required</p>
            <p className="mt-1 text-xs text-muted-foreground">
              {title} tracks rankings, streaks, and community contributions. Create a permanent account to participate.
            </p>
            <div className="mt-4 flex gap-2">
              <Button size="sm" onClick={() => openAuthDialog("register")}>Create Account</Button>
              <Button size="sm" variant="outline" onClick={() => openAuthDialog("login")}>Sign In</Button>
            </div>
          </div>
        </Reveal>
      )}

      <Reveal index={4}>
        <p className="mt-12 inline-flex items-center gap-2 border-t border-border pt-4 font-mono text-[12.5px] text-muted-foreground">
          <span className="size-1.5 rounded-full bg-primary" />
          In build — arriving in a later phase
        </p>
      </Reveal>
    </AppShell>
  );
}
