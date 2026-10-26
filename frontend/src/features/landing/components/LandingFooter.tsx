import { Link } from "react-router-dom";
import { ArrowUpRight } from "@phosphor-icons/react";
import { Reveal } from "@/shared/motion/Reveal";

const FOOTER_GROUPS = [
  {
    title: "Product",
    links: [
      { label: "Question bank", to: "/questions" },
      { label: "Test studio", to: "/tests/new" },
      { label: "Leaderboard", to: "/leaderboard" },
      { label: "Daily challenge", to: "/daily" },
    ],
  },
  {
    title: "Library",
    links: [
      { label: "Resource library", to: "/resources" },
      { label: "Mock interviews", to: "/mock-interviews" },
      { label: "Bookmarks", to: "/me/bookmarks" },
    ],
  },
  {
    title: "Platform",
    links: [
      { label: "Contribute", to: "/contribute" },
      { label: "Admin console", to: "/admin/login" },
    ],
  },
];

export function LandingFooter() {
  return (
    <footer className="border-t border-border bg-background">
      <div className="mx-auto w-full max-w-[1200px] px-5 sm:px-8">
        <div className="grid grid-cols-2 gap-x-6 gap-y-10 py-14 sm:gap-12 sm:py-16 lg:grid-cols-[1.5fr_0.8fr_0.8fr_0.8fr] lg:gap-16">
          <Reveal className="col-span-2 max-w-[34ch] lg:col-span-1">
            <a
              href="#top"
              className="font-serif text-[30px] leading-none text-foreground"
            >
              PlacePrep
            </a>
            <p className="mt-5 text-[16px] leading-[1.65] text-body">
              Structured practice for aptitude, coding and interviews — with
              progress you can actually see.
            </p>
            <Link
              to="/tests/new"
              className="mt-7 inline-flex items-center gap-2 text-[14.5px] font-medium text-primary transition-colors hover:text-primary-hover"
            >
              Start a free test
              <ArrowUpRight weight="bold" className="size-3.5" aria-hidden />
            </Link>
          </Reveal>

          {FOOTER_GROUPS.map((group, index) => (
            <Reveal key={group.title} index={index + 1}>
              <p className="font-mono text-[12px] text-muted-foreground">
                {group.title}
              </p>
              <ul className="mt-5 space-y-3">
                {group.links.map((link) => (
                  <li key={link.to}>
                    <Link
                      to={link.to}
                      className="text-[15px] text-body transition-colors hover:text-foreground"
                    >
                      {link.label}
                    </Link>
                  </li>
                ))}
              </ul>
            </Reveal>
          ))}
        </div>

        <div className="flex flex-col gap-4 border-t border-inner-line py-7 text-[12.5px] text-muted-foreground sm:flex-row sm:items-center sm:justify-between">
          <span>© 2026 PlacePrep. All rights reserved.</span>
          <div className="flex flex-wrap items-center gap-x-6 gap-y-2">
            <a
              href="https://github.com/PrinceMakhansa/placement-training-portal"
              className="inline-flex items-center gap-1.5 transition-colors hover:text-foreground"
            >
              GitHub
              <ArrowUpRight weight="bold" className="size-3" aria-hidden />
            </a>
            <a href="#top" className="transition-colors hover:text-foreground">
              Back to top ↑
            </a>
          </div>
          <span>Built for the placement season.</span>
        </div>
      </div>
    </footer>
  );
}
