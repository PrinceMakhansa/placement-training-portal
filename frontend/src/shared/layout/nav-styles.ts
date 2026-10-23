/** Shared geometry and states for every link and trigger in the site header. */
export const navTriggerClass =
  "flex h-9 items-center gap-1.5 rounded-[5px] px-2.5 text-[13.5px] font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-offset-2 focus-visible:ring-offset-background";

export const navLinkClass =
  "flex h-9 items-center rounded-[5px] px-2.5 text-[13.5px] font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-offset-2 focus-visible:ring-offset-background";

export const navPanelLinkClass =
  "outline-none focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-inset hover:bg-secondary focus-visible:bg-secondary";

export const navGroupHeadingClass =
  "text-[15px] font-semibold tracking-[-0.01em] text-foreground";

export const navAsideHeadingClass = "text-[13px] font-semibold text-foreground";

export const navNoteClass =
  "bg-secondary px-5 py-2.5 text-[13px] leading-[1.5] text-muted-foreground";

/** The floating surface used by every header menu. */
export const navOverlayClass =
  "overflow-hidden rounded-xl bg-card shadow-[0_30px_70px_-30px_rgba(17,17,17,0.45)]"; // taste-skill-ignore — a menu floats above the page
