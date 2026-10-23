import { useEffect, useRef, type KeyboardEvent } from "react";
import { Link } from "react-router-dom";
import { ArrowRight, Flame } from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";
import { NAV_GROUPS } from "@/shared/layout/nav-config";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

type MobileNavProps = {
  open: boolean;
  onClose: () => void;
  marketing?: boolean;
};

const FOCUSABLE = 'a[href], button:not([disabled])';

export function MobileNav({ open, onClose, marketing = false }: MobileNavProps) {
  const containerRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) {
      return;
    }

    containerRef.current?.querySelector<HTMLElement>(FOCUSABLE)?.focus();
  }, [open]);

  function handleKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    if (event.key !== "Tab") {
      return;
    }

    const container = containerRef.current;
    if (!container) {
      return;
    }

    const focusable = Array.from(container.querySelectorAll<HTMLElement>(FOCUSABLE));
    const first = focusable[0];
    const last = focusable[focusable.length - 1];
    const active = document.activeElement;

    if (event.shiftKey && (active === first || !container.contains(active))) {
      event.preventDefault();
      last?.focus();
    } else if (!event.shiftKey && active === last) {
      event.preventDefault();
      first?.focus();
    }
  }

  if (!open) {
    return null;
  }

  return (
    <div
      ref={containerRef}
      id="site-menu"
      onKeyDown={handleKeyDown}
      className="nav-panel-in absolute inset-x-0 top-full z-40 h-[calc(100svh-68px)] overflow-y-auto bg-card lg:hidden"
    >
      <div className="mx-auto w-full max-w-[1120px] px-5 pb-8 pt-4">
        {marketing ? (
          <div className="mb-6 flex flex-col gap-1">
            <a
              href="#how"
              onClick={onClose}
              className="flex h-10 items-center text-[15px] font-medium text-foreground"
            >
              How it works
            </a>
            <a
              href="#faq"
              onClick={onClose}
              className="flex h-10 items-center text-[15px] font-medium text-foreground"
            >
              FAQ
            </a>
          </div>
        ) : null}

        <div className="space-y-7">
          {NAV_GROUPS.map((group) => (
            <section key={group.id}>
              <h2 className="text-[15px] font-semibold tracking-[-0.01em] text-foreground">
                {group.label}
              </h2>
              <p className="mt-1 max-w-[60ch] text-[13px] leading-[1.5] text-muted-foreground">
                {group.summary}
              </p>
              <ul className="mt-2">
                {group.items.map((item) => {
                  const Icon = item.icon;

                  return (
                    <li key={item.to}>
                      <Link
                        to={item.to}
                        onClick={onClose}
                        className={cn(
                          "group/item -mx-2 flex items-start gap-3 rounded-md px-2 py-3 transition-colors",
                          "hover:bg-secondary focus-visible:bg-secondary focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-inset",
                        )}
                      >
                        <Icon
                          weight="bold"
                          aria-hidden
                          className="mt-[3px] size-4 shrink-0 text-muted-foreground transition-colors group-hover/item:text-foreground"
                        />
                        <span className="min-w-0 flex-1">
                          <span className="flex flex-wrap items-baseline gap-x-2 gap-y-0.5">
                            <span className="text-[14px] font-medium text-foreground">
                              {item.label}
                            </span>
                            {item.status === "soon" ? (
                              <span className="text-[13px] font-normal text-warning">
                                Soon
                              </span>
                            ) : null}
                          </span>
                          <span className="mt-0.5 block max-w-[62ch] text-[13px] leading-[1.5] text-muted-foreground">
                            {item.description}
                          </span>
                        </span>
                        <ArrowRight
                          weight="bold"
                          aria-hidden
                          className="mt-[5px] size-3.5 shrink-0 text-muted-foreground"
                        />
                      </Link>
                    </li>
                  );
                })}
              </ul>
              {group.aside ? (
                <div className="mt-2 rounded-lg bg-secondary p-3.5">
                  <p className="text-[13px] font-semibold text-foreground">
                    {group.aside.title}
                  </p>
                  <ul className="mt-2 space-y-2.5">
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
                </div>
              ) : null}
            </section>
          ))}
        </div>

        {marketing ? null : <MobileAccount onClose={onClose} />}
      </div>
    </div>
  );
}

function MobileAccount({ onClose }: { onClose: () => void }) {
  const user = useSessionStore((state) => state.user);
  const logout = useSessionStore((state) => state.logout);
  const openModal = useSessionStore((state) => state.openModal);

  function handleSetNickname() {
    onClose();
    openModal();
  }

  function handleLogout() {
    onClose();
    logout();
  }

  return (
    <div className="mt-7 rounded-lg bg-secondary p-4">
      {user ? (
        <>
          <div className="flex items-center justify-between gap-3">
            <span className="truncate text-[14px] font-medium text-foreground">
              {user.nickname}
            </span>
            <span className="flex shrink-0 items-center gap-1.5 text-[13px] font-medium text-warning">
              <Flame weight="bold" aria-hidden className="size-3.5" />
              {user.currentStreak ?? 0} day streak
            </span>
          </div>
          <div className="mt-3 flex items-center gap-4">
            <Link
              to="/admin/questions"
              onClick={onClose}
              className="text-[13px] font-medium text-muted-foreground transition-colors hover:text-foreground"
            >
              Admin
            </Link>
            <button
              type="button"
              onClick={handleLogout}
              className="text-[13px] font-medium text-muted-foreground transition-colors hover:text-foreground"
            >
              Log out
            </button>
          </div>
        </>
      ) : (
        <>
          <p className="text-[13px] leading-[1.5] text-muted-foreground">
            Pick a nickname to keep your streak, attempts and bookmarks together.
          </p>
          <button
            type="button"
            onClick={handleSetNickname}
            className="mt-3 h-9 w-full rounded-[5px] bg-foreground text-[13.5px] font-medium text-background transition-colors hover:bg-primary-hover active:scale-[0.99]"
          >
            Set nickname
          </button>
          <Link
            to="/admin/questions"
            onClick={onClose}
            className="mt-3 inline-block text-[13px] font-medium text-muted-foreground transition-colors hover:text-foreground"
          >
            Admin
          </Link>
        </>
      )}
    </div>
  );
}
