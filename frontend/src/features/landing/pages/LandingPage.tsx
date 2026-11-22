import { MarketingNav } from "@/features/landing/components/MarketingNav";
import { HeroSection } from "@/features/landing/components/HeroSection";
import { FeatureShowcase } from "@/features/landing/components/FeatureShowcase";
import { HowItWorks } from "@/features/landing/components/HowItWorks";
import { FaqAccordion } from "@/features/landing/components/FaqAccordion";
import { LandingFooter } from "@/features/landing/components/LandingFooter";
import { DailyQuestionPrompt } from "@/features/landing/components/DailyQuestionPrompt";
import { HomeStrip } from "@/features/landing/components/HomeStrip";

export function LandingPage() {
  return (
    <div className="text-foreground">
      <MarketingNav />
      <HeroSection />
      <HomeStrip />
      <FeatureShowcase />
      <HowItWorks />
      <FaqAccordion />
      <DailyQuestionPrompt />
      <LandingFooter />
    </div>
  );
}
