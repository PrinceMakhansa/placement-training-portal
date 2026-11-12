import { Target } from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

type AuthRequiredGateProps = {
  title: string;
  description: string;
};

export function AuthRequiredGate({ title, description }: AuthRequiredGateProps) {
  const openAuthDialog = useSessionStore((state) => state.openAuthDialog);

  return (
    <AppShell className="flex min-h-[60vh] items-center justify-center">
      <section className="w-full max-w-md rounded-2xl border border-border bg-card px-6 py-10 text-center">
        <Target weight="bold" className="mx-auto size-10 text-primary" aria-hidden />
        <h1 className="mt-4 font-serif text-2xl text-foreground">{title}</h1>
        <p className="mt-2 text-sm leading-relaxed text-muted-foreground">{description}</p>
        <Button className="mt-6" onClick={() => openAuthDialog("guest")}>
          Choose a nickname
        </Button>
      </section>
    </AppShell>
  );
}
