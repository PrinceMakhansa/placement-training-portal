import { Check } from "@phosphor-icons/react";
import { LandingButton } from "@/features/landing/components/LandingButton";

export function MarketingNav() {
  return (
    <nav className="sticky top-0 z-50 border-b border-border bg-background">
      <div className="mx-auto flex h-[68px] w-full max-w-[1120px] items-center gap-9 px-6">
        <a
          href="#top"
          className="flex items-center gap-2.5 text-[17px] font-semibold tracking-[-0.01em] text-foreground"
        >
          <span className="grid size-[26px] place-items-center rounded-md bg-foreground text-background">
            <Check weight="bold" className="size-[15px]" />
          </span>
          PlacePrep
        </a>
        <div className="flex gap-6 text-[14.5px] text-muted-foreground max-[640px]:hidden">
          <a href="#inside" className="transition-colors hover:text-foreground">
            Features
          </a>
          <a href="#how" className="transition-colors hover:text-foreground">
            How it works
          </a>
          <a href="#faq" className="transition-colors hover:text-foreground">
            FAQ
          </a>
        </div>
        <div className="ml-auto">
          <LandingButton href="#start">Start practicing</LandingButton>
        </div>
      </div>
    </nav>
  );
}
