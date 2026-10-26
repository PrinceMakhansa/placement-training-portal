import { MarketingNav } from "@/features/landing/components/MarketingNav";
import { HeroSection } from "@/features/landing/components/HeroSection";
import { FeatureShowcase } from "@/features/landing/components/FeatureShowcase";
import { HowItWorks } from "@/features/landing/components/HowItWorks";
import { FaqAccordion } from "@/features/landing/components/FaqAccordion";
import { LandingFooter } from "@/features/landing/components/LandingFooter";
import { DailyChallengeCard } from "@/features/daily/components/DailyChallengeCard";

export function LandingPage() {
  return (
    <div className="text-foreground">
      <MarketingNav />
      <HeroSection />
      <section className="mx-auto w-full max-w-[1200px] px-6 pb-16">
        <div className="mb-5 flex flex-wrap items-baseline justify-between gap-2">
          <div>
            <p className="font-mono text-[11px] uppercase tracking-[0.12em] text-primary">
              Question of the day
            </p>
            <h2 className="mt-1.5 font-serif text-2xl leading-tight tracking-[-0.02em] text-foreground">
              A small daily ritual
            </h2>
          </div>
          <p className="max-w-sm text-sm leading-relaxed text-body">
            One question for the whole campus, one streak to keep. Show up, answer, move on.
          </p>
        </div>
        <DailyChallengeCard compact />
      </section>
      <FeatureShowcase />
      <HowItWorks />
      <FaqAccordion />
      <LandingFooter />
    </div>
  );
}
