import { useEffect, useRef, type FocusEvent, type KeyboardEvent } from "react";
import { Link } from "react-router-dom";
import { CaretDown } from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";
import type { NavGroup, NavItem } from "@/shared/layout/nav-config";
import { useLeaderboardLiveStore } from "@/features/leaderboard/store";
import {
  navAsideHeadingClass,
  navGroupHeadingClass,
  navNoteClass,
  navOverlayClass,
  navPanelLinkClass,
  navTriggerClass,
} from "@/shared/layout/nav-styles";

const OPEN_DELAY = 70;
const CLOSE_DELAY = 160;

type NavMenuProps = {
  label: string;
  groups: NavGroup[];
  isOpen: boolean;
  onOpen: () => void;
  onClose: () => void;
  isActive?: boolean;
  /** Several groups side by side, used by the landing page's all-features panel. */
  multi?: boolean;
  className?: string;
};

function ComingSoon() {
  return (
    <span className="text-[13px] font-normal text-warning">Soon</span>
  );
}

function PanelItem({
  item,
  compact,
  onNavigate,
}: {
  item: NavItem;
  compact?: boolean;
  onNavigate: () => void;
}) {
  const Icon = item.icon;
  const isLeaderboardLive = useLeaderboardLiveStore((state) => state.isLive);
  const showLiveDot = item.to === "/leaderboard" && isLeaderboardLive;

  return (
    <li>
      <Link
        to={item.to}
        onClick={onNavigate}
        className={cn(
          "group/item -mx-2 flex items-start gap-3 rounded-md px-2 py-2.5 transition-colors",
          navPanelLinkClass,
        )}
      >
        <Icon
          weight="bold"
          aria-hidden
          className="mt-[3px] size-4 shrink-0 text-muted-foreground transition-colors group-hover/item:text-foreground"
        />
        <span className="min-w-0">
          <span className="flex flex-wrap items-baseline gap-x-2 gap-y-0.5">
            <span className="text-[13.5px] font-medium text-foreground">
              {item.label}
            </span>
            {showLiveDot ? (
              <span className="inline-flex items-center gap-1 font-mono text-[10px] uppercase tracking-[0.08em] text-success">
                <span className="size-1.5 animate-pulse rounded-full bg-success" />
                live
              </span>
            ) : item.status === "soon" ? (
              <ComingSoon />
            ) : null}
          </span>
          <span
            className={cn(
              "mt-0.5 block text-[13px] leading-[1.5] text-muted-foreground",
              compact && "line-clamp-2",
            )}
          >
            {compact ? item.shortDescription : item.description}
          </span>
        </span>
      </Link>
    </li>
  );
}

function PanelColumn({
  group,
  compact,
  onNavigate,
}: {
  group: NavGroup;
  compact?: boolean;
  onNavigate: () => void;
}) {
  return (
    <div>
      <p className={navGroupHeadingClass}>{group.label}</p>
      <p className="mt-1 text-[13px] leading-[1.5] text-muted-foreground">
        {group.summary}
      </p>
      <ul className="mt-3 space-y-0.5">
        {group.items.map((item) => (
          <PanelItem
            key={item.to}
            item={item}
            compact={compact}
            onNavigate={onNavigate}
          />
        ))}
      </ul>
    </div>
  );
}

export function NavMenu({
  label,
  groups,
  isOpen,
  onOpen,
  onClose,
  isActive = false,
  multi = false,
  className,
}: NavMenuProps) {
  const wrapperRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const panelRef = useRef<HTMLDivElement>(null);
  const openTimer = useRef<number | null>(null);
  const closeTimer = useRef<number | null>(null);
  const focusFirstOnOpen = useRef(false);
  const isOpenRef = useRef(isOpen);

  useEffect(() => {
    isOpenRef.current = isOpen;
  }, [isOpen]);

  const group = groups[0];
  const hasAside = !multi && Boolean(group?.aside);

  function clearTimers() {
    if (openTimer.current !== null) {
      window.clearTimeout(openTimer.current);
      openTimer.current = null;
    }
    if (closeTimer.current !== null) {
      window.clearTimeout(closeTimer.current);
      closeTimer.current = null;
    }
  }

  useEffect(() => clearTimers, []);

  useEffect(() => {
    if (!isOpen || !focusFirstOnOpen.current) {
      return;
    }

    focusFirstOnOpen.current = false;
    panelRef.current?.querySelector<HTMLElement>("a")?.focus();
  }, [isOpen]);

  useEffect(() => {
    if (!isOpen) {
      return;
    }

    function handlePointerDown(event: PointerEvent) {
      if (!wrapperRef.current?.contains(event.target as Node)) {
        onClose();
      }
    }

    function handleEscape(event: globalThis.KeyboardEvent) {
      if (event.key === "Escape") {
        onClose();
        triggerRef.current?.focus();
      }
    }

    document.addEventListener("pointerdown", handlePointerDown);
    document.addEventListener("keydown", handleEscape);

    return () => {
      document.removeEventListener("pointerdown", handlePointerDown);
      document.removeEventListener("keydown", handleEscape);
    };
  }, [isOpen, onClose]);

  function handlePointerEnter() {
    clearTimers();
    if (isOpen) {
      return;
    }
    openTimer.current = window.setTimeout(onOpen, OPEN_DELAY);
  }

  function handlePointerLeave() {
    clearTimers();
    closeTimer.current = window.setTimeout(() => {
      // Another menu may have taken over while this one was fading out.
      if (isOpenRef.current) {
        onClose();
      }
    }, CLOSE_DELAY);
  }

  function handleTriggerClick() {
    clearTimers();
    if (isOpen) {
      onClose();
    } else {
      onOpen();
    }
  }

  function handleTriggerKeyDown(event: KeyboardEvent<HTMLButtonElement>) {
    if (event.key === "Escape" && isOpen) {
      event.preventDefault();
      onClose();
      return;
    }

    if (event.key === "ArrowDown") {
      event.preventDefault();
      focusFirstOnOpen.current = true;
      onOpen();
    }
  }

  function handleBlur(event: FocusEvent<HTMLDivElement>) {
    const next = event.relatedTarget as Node | null;
    if (isOpen && next && !wrapperRef.current?.contains(next)) {
      onClose();
    }
  }

  return (
    <div
      ref={wrapperRef}
      className={cn("relative", className)}
      onPointerEnter={handlePointerEnter}
      onPointerLeave={handlePointerLeave}
      onBlur={handleBlur}
    >
      <button
        ref={triggerRef}
        type="button"
        aria-expanded={isOpen}
        onClick={handleTriggerClick}
        onKeyDown={handleTriggerKeyDown}
        className={cn(
          navTriggerClass,
          isActive || isOpen
            ? "text-foreground"
            : "text-muted-foreground hover:text-foreground",
        )}
      >
        {label}
        <CaretDown
          weight="bold"
          aria-hidden
          className={cn(
            "size-3 text-muted-foreground transition-transform duration-200",
            isOpen && "-rotate-180",
          )}
        />
      </button>

      {isOpen ? (
        <div
          ref={panelRef}
          className={cn(
            "nav-panel-in absolute left-0 top-full z-50 pt-2",
            multi
              ? "w-[min(860px,calc(100vw-2.5rem))]"
              : hasAside
                ? "w-[min(660px,calc(100vw-2.5rem))]"
                : "w-[min(400px,calc(100vw-2.5rem))]",
          )}
        >
          <div className={navOverlayClass}>
            {multi ? (
              <div className="grid grid-cols-3 gap-x-6 p-5">
                {groups.map((entry) => (
                  <PanelColumn key={entry.id} group={entry} compact onNavigate={onClose} />
                ))}
              </div>
            ) : (
              <div
                className={cn(
                  "p-5",
                  hasAside && "grid grid-cols-[1fr_232px] gap-5",
                )}
              >
                <PanelColumn group={group} onNavigate={onClose} />
                {group.aside ? (
                  <aside className="rounded-lg bg-secondary p-3.5">
                    <p className={navAsideHeadingClass}>{group.aside.title}</p>
                    <ul className="mt-2.5 space-y-2.5">
                      {group.aside.items.map((entry) => (
                        <li key={entry.label}>
                          <span className="text-[13.5px] font-medium text-foreground">
                            {entry.label}
                          </span>
                          <span className="mt-0.5 block text-[13px] leading-[1.5] text-muted-foreground">
                            {entry.description}
                          </span>
                        </li>
                      ))}
                    </ul>
                  </aside>
                ) : null}
              </div>
            )}

            {!multi && group.note ? (
              <p className={navNoteClass}>{group.note}</p>
            ) : null}
          </div>
        </div>
      ) : null}
    </div>
  );
}
