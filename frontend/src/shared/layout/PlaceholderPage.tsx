import { AppShell } from "@/shared/layout/AppShell";

type PlaceholderPageProps = {
  kicker: string;
  title: string;
  body: string;
};

export function PlaceholderPage({ kicker, title, body }: PlaceholderPageProps) {
  return (
    <AppShell>
      <div className="max-w-[62ch]">
        <p className="font-mono text-xs uppercase tracking-[0.12em] text-muted-foreground">
          {kicker}
        </p>
        <h1 className="mt-4 font-serif text-4xl leading-[1.08] tracking-[-0.02em] text-foreground">
          {title}
        </h1>
        <p className="mt-4 text-base text-muted-foreground">{body}</p>
      </div>
    </AppShell>
  );
}
