import { Check } from "@phosphor-icons/react";

export function LandingFooter() {
  return (
    <footer className="border-t border-border py-[34px]">
      <div className="mx-auto flex w-full max-w-[1120px] flex-wrap items-center gap-7 px-6">
        <a
          href="#top"
          className="flex items-center gap-2.5 text-[15px] font-semibold tracking-[-0.01em] text-foreground"
        >
          <span className="grid size-[22px] place-items-center rounded-md bg-foreground text-background">
            <Check weight="bold" className="size-[13px]" />
          </span>
          PlacePrep
        </a>
        <div className="flex gap-5 text-[13.5px] text-muted-foreground">
          <a href="#inside" className="transition-colors hover:text-foreground">
            Inside
          </a>
          <a href="#faq" className="transition-colors hover:text-foreground">
            FAQ
          </a>
          <a
            href="https://github.com/PrinceMakhansa/placement-training-portal"
            className="transition-colors hover:text-foreground"
          >
            GitHub
          </a>
        </div>
        <div className="ml-auto font-mono text-[11.5px] text-muted-foreground max-[640px]:ml-0">
          Semester 5 · .NET project · two students
        </div>
      </div>
    </footer>
  );
}
