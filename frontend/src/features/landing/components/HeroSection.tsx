import { useRef } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowRight } from "@phosphor-icons/react";
import { Reveal } from "@/shared/motion/Reveal";
import {
  gsap,
  prefersReducedMotion,
  useGSAP,
} from "@/shared/motion/gsap";
import { LandingButton } from "@/features/landing/components/LandingButton";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

const READINESS = [
  { label: "Quantitative", value: 84 },
  { label: "DSA", value: 72 },
  { label: "Interviews", value: 65 },
];

function ReadinessCard({ onStart }: { onStart: () => void }) {
  const cardRef = useRef<HTMLDivElement>(null);
  const scoreRef = useRef<HTMLSpanElement>(null);

  useGSAP(
    () => {
      const score = scoreRef.current;
      if (!score) {
        return;
      }

      if (prefersReducedMotion()) {
        score.textContent = "78";
        return;
      }

      const counter = { value: 0 };
      score.textContent = "0";

      gsap.to(counter, {
        value: 78,
        duration: 1.2,
        ease: "power2.out",
        delay: 0.35,
        onUpdate: () => {
          score.textContent = String(Math.round(counter.value));
        },
      });

      const bars = cardRef.current?.querySelectorAll("[data-readiness-bar]");
      if (bars?.length) {
        gsap.fromTo(
          bars,
          { scaleX: 0 },
          {
            scaleX: 1,
            duration: 0.95,
            stagger: 0.12,
            ease: "power2.out",
            delay: 0.25,
            transformOrigin: "left center",
          },
        );
      }
    },
    { scope: cardRef },
  );

  return (
    <div
      ref={cardRef}
      className="w-full max-w-[580px] self-center rounded-xl border border-border bg-card"
    >
      <div className="flex items-center justify-between gap-4 border-b border-inner-line px-5 py-4 sm:px-6">
        <span className="flex items-center gap-2 font-mono text-[12.5px] text-muted-foreground">
          <span className="size-1.5 rounded-full bg-primary" aria-hidden />
          <span className="text-foreground">Placement readiness</span>
        </span>
        <span className="font-mono text-[11.5px] text-muted-foreground">
          Updated today
        </span>
      </div>

      <div className="px-5 pt-6 sm:px-6">
        <div className="flex items-start justify-between gap-6">
          <div>
            <p className="font-mono text-[11.5px] text-muted-foreground">
              Overall score
            </p>
            <div className="mt-1.5 flex items-baseline gap-1.5">
              <span
                ref={scoreRef}
                className="font-serif text-[64px] leading-none tracking-[-0.03em] text-foreground tabular-nums"
              >
                78
              </span>
              <span className="font-mono text-[13px] text-muted-foreground">
                /100
              </span>
            </div>
          </div>
          <div className="rounded-lg bg-primary/8 px-3 py-2 text-right">
            <p className="font-mono text-[15px] font-medium text-primary">+6</p>
            <p className="font-mono text-[10.5px] text-muted-foreground">
              this week
            </p>
          </div>
        </div>

        <p className="mt-4 max-w-[42ch] text-[14.5px] leading-[1.55] text-body">
          You&apos;re improving fastest in quantitative. Interviews are the next
          unlock.
        </p>
      </div>

      <div className="mt-6 space-y-4 px-5 pb-6 sm:px-6">
        {READINESS.map((item) => (
          <div key={item.label}>
            <div className="flex items-baseline justify-between gap-3 font-mono text-[11.5px]">
              <span className="text-muted-foreground">{item.label}</span>
              <span className="tabular-nums text-foreground">{item.value}</span>
            </div>
            <div className="mt-2 h-1.5 rounded-sm bg-border">
              <span
                data-readiness-bar
                className="block h-full rounded-sm bg-primary"
                style={{ width: `${item.value}%` }}
              />
            </div>
          </div>
        ))}
      </div>

      <div className="flex items-center justify-between gap-4 border-t border-inner-line px-5 py-4 sm:px-6">
        <div>
          <p className="font-mono text-[10.5px] text-primary">
            Next best step
          </p>
          <p className="mt-1 text-[15px] font-medium text-foreground">
            Take a quantitative mock
          </p>
          <p className="mt-0.5 font-mono text-[11px] text-muted-foreground">
            12 questions · 20 min
          </p>
        </div>
        <button
          type="button"
          onClick={onStart}
          aria-label="Start a quantitative mock test"
          className="grid size-10 shrink-0 place-items-center rounded-lg bg-primary text-primary-foreground transition-[background-color,transform] outline-none hover:bg-primary-hover focus-visible:ring-2 focus-visible:ring-primary/30 focus-visible:ring-offset-2 focus-visible:ring-offset-background active:scale-[0.98]"
        >
          <ArrowRight weight="bold" className="size-4" aria-hidden />
        </button>
      </div>
    </div>
  );
}

export function HeroSection() {
  const status = useSessionStore((state) => state.status);
  const openModal = useSessionStore((state) => state.openModal);
  const navigate = useNavigate();
  const heroRef = useRef<HTMLElement>(null);

  useGSAP(
    () => {
      if (prefersReducedMotion()) {
        return;
      }

      const parts = heroRef.current?.querySelectorAll("[data-hero-part]");
      if (!parts?.length) {
        return;
      }

      gsap.fromTo(
        parts,
        { autoAlpha: 0, y: 26 },
        {
          autoAlpha: 1,
          y: 0,
          duration: 0.9,
          stagger: 0.09,
          ease: "power3.out",
        },
      );
    },
    { scope: heroRef },
  );

  function handleStartPracticing() {
    if (status === "authenticated") {
      navigate("/tests");
    } else {
      openModal();
    }
  }

  return (
    <header
      ref={heroRef}
      id="top"
      className="mx-auto flex w-full max-w-[1200px] flex-col gap-14 px-5 pb-20 pt-16 sm:px-8 lg:flex-row lg:items-center lg:gap-[72px] lg:pb-24 lg:pt-24"
    >
      <div className="max-w-[566px] flex-1">
        <p data-hero-part className="font-mono text-[13px] text-body">
          Placement practice, without the panic
        </p>
        <h1
          data-hero-part
          className="mt-5 font-serif text-[clamp(46px,6.2vw,88px)] font-normal leading-[0.98] tracking-[-0.025em] text-foreground"
        >
          Level up your skills.{" "}
          <em className="italic">Lock in your placement.</em>
        </h1>
        <p
          data-hero-part
          className="mt-6 max-w-[470px] text-[19px] leading-[1.55] text-body"
        >
          Timed tests, coding problems, mock interviews and a live leaderboard —
          with one question a day to keep the habit alive.
        </p>
        <div data-hero-part className="mt-8 flex flex-wrap gap-3">
          <LandingButton onClick={handleStartPracticing}>
            Start practicing
          </LandingButton>
          <LandingButton href="#features" quiet>
            Look inside
          </LandingButton>
        </div>
        <p
          data-hero-part
          className="mt-6 font-mono text-[13px] text-muted-foreground"
        >
          8 topics · 3 difficulty levels · no sign-up · free
        </p>
      </div>

      <Reveal index={2} className="flex flex-1 justify-center lg:justify-end">
        <ReadinessCard onStart={handleStartPracticing} />
      </Reveal>
    </header>
  );
}
