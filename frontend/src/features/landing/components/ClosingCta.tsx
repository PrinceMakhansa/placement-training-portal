import { useNavigate } from "react-router-dom";
import { ArrowRight } from "@phosphor-icons/react";
import { Reveal } from "@/shared/motion/Reveal";
import { LandingButton } from "@/features/landing/components/LandingButton";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

export function ClosingCta() {
  const status = useSessionStore((state) => state.status);
  const openModal = useSessionStore((state) => state.openModal);
  const navigate = useNavigate();

  function handleStartPracticing() {
    if (status === "authenticated") {
      navigate("/tests");
    } else {
      openModal();
    }
  }

  return (
    <section
      id="start"
      className="mx-auto w-full max-w-[1120px] px-6 pt-[110px] pb-[120px] text-center"
    >
      <Reveal index={0}>
        <h2 className="mx-auto mb-[18px] max-w-[22ch] font-serif text-[clamp(34px,4.4vw,54px)] font-medium leading-[1.08] tracking-[-0.025em] text-foreground">
          The offer letter goes to <em>whoever practiced.</em>
        </h2>
      </Reveal>
      <Reveal index={1}>
        <p className="mb-[34px] text-muted-foreground">
          Start with today's question. It takes two minutes.
        </p>
      </Reveal>
      <Reveal index={2}>
        <LandingButton onClick={handleStartPracticing}>
          <ArrowRight weight="bold" className="size-4" />
          Start practicing
        </LandingButton>
        <p className="mt-4 font-mono text-xs text-muted-foreground">
          No sign-up · no payment · works on any device
        </p>
      </Reveal>
    </section>
  );
}
