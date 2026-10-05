import { MarketingNav } from "@/features/landing/components/MarketingNav";
import { HeroSection } from "@/features/landing/components/HeroSection";
import { ProofBar } from "@/features/landing/components/ProofBar";
import { BentoGrid } from "@/features/landing/components/BentoGrid";
import { HowItWorks } from "@/features/landing/components/HowItWorks";
import { FaqAccordion } from "@/features/landing/components/FaqAccordion";
import { ClosingCta } from "@/features/landing/components/ClosingCta";
import { LandingFooter } from "@/features/landing/components/LandingFooter";

export function LandingPage() {
  return (
    <div className="bg-background text-foreground">
      <MarketingNav />
      <HeroSection />
      <ProofBar />
      <BentoGrid />
      <HowItWorks />
      <FaqAccordion />
      <ClosingCta />
      <LandingFooter />
    </div>
  );
}
