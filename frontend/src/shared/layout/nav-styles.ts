/** Shared geometry and states for every link and trigger in the site header. */
export const navTriggerClass =
  "flex h-10 items-center gap-1.5 rounded-lg px-3 text-[14.5px] font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:ring-offset-2 focus-visible:ring-offset-background";

export const navLinkClass =
  "flex h-10 items-center rounded-lg px-3 text-[14.5px] font-medium transition-colors outline-none hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:ring-offset-2 focus-visible:ring-offset-background";

export const navPanelLinkClass =
  "outline-none focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:ring-inset hover:bg-secondary focus-visible:bg-secondary";

export const navGroupHeadingClass =
  "text-[15px] font-semibold tracking-[-0.01em] text-foreground";

export const navAsideHeadingClass = "text-[13px] font-semibold text-foreground";

export const navNoteClass =
  "border-t border-inner-line bg-secondary px-5 py-3 text-[13px] leading-[1.5] text-muted-foreground";

/** The floating surface used by every header menu. */
export const navOverlayClass =
  "overflow-hidden rounded-xl border border-border bg-card";
