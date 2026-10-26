import { useCallback, useEffect, useRef, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { List, X } from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";
import { NavMenu } from "@/shared/layout/NavMenu";
import { AccountMenu } from "@/shared/layout/AccountMenu";
import { MobileNav } from "@/shared/layout/MobileNav";
import { navLinkClass } from "@/shared/layout/nav-styles";
import {
  NAV_GROUPS,
  isGroupActive,
} from "@/shared/layout/nav-config";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

export type NavbarVariant = "app" | "marketing";

type NavbarProps = {
  variant?: NavbarVariant;
  className?: string;
};

function Brand({ marketing }: { marketing: boolean }) {
  const content = (
    <span className="font-serif text-[27px] leading-none tracking-[-0.01em] text-foreground">
      PlacePrep
    </span>
  );

  const className =
    "mr-2 flex shrink-0 items-center rounded-md outline-none focus-visible:ring-2 focus-visible:ring-ring/40 focus-visible:ring-offset-4 focus-visible:ring-offset-background";

  if (marketing) {
    return (
      <a href="#top" className={className}>
        {content}
      </a>
    );
  }

  return (
    <Link to="/" className={className}>
      {content}
    </Link>
  );
}

function SessionArea() {
  const user = useSessionStore((state) => state.user);
  const openAuthDialog = useSessionStore((state) => state.openAuthDialog);
  const logout = useSessionStore((state) => state.logout);

  if (!user) {
    return (
      <div className="flex items-center gap-2">
        <button
          type="button"
          onClick={() => openAuthDialog("guest")}
          className="h-9 rounded-lg bg-primary px-3.5 text-[13.5px] font-medium text-primary-foreground transition-[background-color,transform] outline-none hover:bg-primary-hover focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:ring-offset-2 focus-visible:ring-offset-background active:scale-[0.99]"
        >
          Guest Practice
        </button>
        <button
          type="button"
          onClick={() => openAuthDialog("login")}
          className="h-9 rounded-lg border border-border px-3.5 text-[13.5px] font-medium text-foreground transition-colors hover:bg-secondary focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:ring-offset-2 focus-visible:ring-offset-background"
        >
          Sign In
        </button>
      </div>
    );
  }

  if (user.isGuest) {
    return (
      <div className="flex items-center gap-2">
        <Link
          to="/tests/new"
          className="flex h-9 items-center rounded-lg bg-primary px-3.5 text-[13.5px] font-medium text-primary-foreground transition-[background-color,transform] outline-none hover:bg-primary-hover focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:ring-offset-2 focus-visible:ring-offset-background active:scale-[0.99]"
        >
          Start a test
        </Link>
        <div className="flex h-9 items-center gap-1.5 rounded-lg border border-border bg-secondary/60 px-2.5 text-[13px] font-medium text-foreground">
          <span className="text-muted-foreground font-normal">Guest:</span>
          <span className="max-w-[120px] truncate font-mono">{user.nickname}</span>
        </div>
        <button
          type="button"
          onClick={() => openAuthDialog("register")}
          className="h-9 rounded-lg border border-primary/30 bg-primary/10 px-3 text-[13px] font-medium text-primary transition-colors hover:bg-primary/15 outline-none focus-visible:ring-2 focus-visible:ring-ring/30"
        >
          Save Account
        </button>
        <button
          type="button"
          onClick={logout}
          title="Exit guest session"
          className="h-9 rounded-lg px-2 text-[13px] font-medium text-muted-foreground transition-colors hover:bg-secondary hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-ring/30"
        >
          Exit
        </button>
      </div>
    );
  }

  return (
    <div className="flex items-center gap-2">
      <Link
        to="/tests/new"
        className="flex h-9 items-center rounded-lg bg-primary px-4 text-[13.5px] font-medium text-primary-foreground transition-[background-color,transform] outline-none hover:bg-primary-hover focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:ring-offset-2 focus-visible:ring-offset-background active:scale-[0.99]"
      >
        Start a test
      </Link>
      <AccountMenu />
    </div>
  );
}

function MarketingAction() {
  const user = useSessionStore((state) => state.user);
  const openAuthDialog = useSessionStore((state) => state.openAuthDialog);
  const logout = useSessionStore((state) => state.logout);
  const navigate = useNavigate();

  function handleStartPracticing() {
    if (user) {
      navigate("/tests");
    } else {
      openAuthDialog("guest");
    }
  }

  return (
    <div className="flex items-center gap-2.5">
      <button
        type="button"
        onClick={handleStartPracticing}
        className="h-10 shrink-0 rounded-lg bg-primary px-5 text-[14px] font-medium text-primary-foreground transition-[background-color,transform] outline-none hover:bg-primary-hover focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:ring-offset-2 focus-visible:ring-offset-background active:scale-[0.99]"
      >
        Start practicing
      </button>

      {!user && (
        <button
          type="button"
          onClick={() => openAuthDialog("login")}
          className="hidden h-10 rounded-lg border border-border px-4 text-[13.5px] font-medium text-foreground transition-colors hover:bg-secondary focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:ring-offset-2 focus-visible:ring-offset-background sm:inline-flex sm:items-center"
        >
          Sign in
        </button>
      )}

      {user && (
        <div className="hidden items-center gap-2.5 lg:flex">
          {user.isGuest ? (
            <>
              <div className="flex h-9 items-center gap-1.5 rounded-lg border border-border bg-secondary/60 px-2.5 text-[13px] font-medium text-foreground">
                <span className="text-muted-foreground font-normal">Guest:</span>
                <span className="max-w-[120px] truncate font-mono">{user.nickname}</span>
              </div>
              <button
                type="button"
                onClick={() => openAuthDialog("register")}
                className="h-9 rounded-lg border border-primary/30 bg-primary/10 px-3 text-[13px] font-medium text-primary transition-colors hover:bg-primary/15 outline-none focus-visible:ring-2 focus-visible:ring-ring/30"
              >
                Save account
              </button>
              <button
                type="button"
                onClick={logout}
                title="Exit guest session"
                className="h-9 rounded-lg px-2 text-[13px] font-medium text-muted-foreground transition-colors hover:bg-secondary hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-ring/30"
              >
                Exit
              </button>
            </>
          ) : (
            <AccountMenu />
          )}
        </div>
      )}
    </div>
  );
}

export function Navbar({ variant = "app", className }: NavbarProps) {
  const marketing = variant === "marketing";
  const { pathname } = useLocation();
  const [openId, setOpenId] = useState<string | null>(null);
  const [mobileOpen, setMobileOpen] = useState(false);
  const menuButtonRef = useRef<HTMLButtonElement>(null);

  const closeMenu = useCallback(() => setOpenId(null), []);
  const closeMobile = useCallback(() => setMobileOpen(false), []);

  const [lastPath, setLastPath] = useState(pathname);
  if (lastPath !== pathname) {
    setLastPath(pathname);
    setOpenId(null);
    setMobileOpen(false);
  }

  useEffect(() => {
    if (!mobileOpen) {
      return;
    }

    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";

    function handleKeyDown(event: globalThis.KeyboardEvent) {
      if (event.key === "Escape") {
        setMobileOpen(false);
        menuButtonRef.current?.focus();
      }
    }

    document.addEventListener("keydown", handleKeyDown);

    return () => {
      document.body.style.overflow = previousOverflow;
      document.removeEventListener("keydown", handleKeyDown);
    };
  }, [mobileOpen]);

  useEffect(() => {
    const media = window.matchMedia("(min-width: 1024px)");

    function handleChange(event: MediaQueryListEvent) {
      if (event.matches) {
        setMobileOpen(false);
      }
    }

    media.addEventListener("change", handleChange);
    return () => media.removeEventListener("change", handleChange);
  }, []);

  return (
    <header
      className={cn(
        "sticky top-0 z-50 border-b border-border bg-background",
        className,
      )}
    >
      <div className="mx-auto flex h-[72px] w-full max-w-[1200px] items-center px-5 sm:px-8">
        <Brand marketing={marketing} />

        {marketing ? (
          <nav aria-label="Main" className="ml-7 hidden items-center gap-0.5 lg:flex">
            <NavMenu
              label="Features"
              groups={NAV_GROUPS}
              multi
              isOpen={openId === "features"}
              onOpen={() => setOpenId("features")}
              onClose={closeMenu}
            />
            <a href="#how" className={cn(navLinkClass, "text-body")}>
              How it works
            </a>
            <a href="#faq" className={cn(navLinkClass, "text-body")}>
              FAQ
            </a>
          </nav>
        ) : (
          <nav aria-label="Main" className="ml-6 hidden items-center gap-0.5 lg:flex">
            {NAV_GROUPS.map((group) => (
              <NavMenu
                key={group.id}
                label={group.label}
                groups={[group]}
                isOpen={openId === group.id}
                onOpen={() => setOpenId(group.id)}
                onClose={closeMenu}
                isActive={isGroupActive(pathname, group)}
              />
            ))}
          </nav>
        )}

        <div className="ml-auto flex items-center gap-2.5">
          {marketing ? (
            <MarketingAction />
          ) : (
            <div className="hidden lg:block">
              <SessionArea />
            </div>
          )}
          <button
            ref={menuButtonRef}
            type="button"
            aria-label={mobileOpen ? "Close menu" : "Open menu"}
            aria-expanded={mobileOpen}
            aria-controls="site-menu"
            onClick={() => setMobileOpen((open) => !open)}
            className={cn(
              "grid size-10 place-items-center rounded-lg text-foreground transition-colors outline-none hover:bg-secondary focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:ring-offset-2 focus-visible:ring-offset-background lg:hidden",
              mobileOpen && "bg-secondary",
            )}
          >
            {mobileOpen ? (
              <X weight="bold" aria-hidden className="size-5" />
            ) : (
              <List weight="bold" aria-hidden className="size-5" />
            )}
          </button>
        </div>
      </div>

      <MobileNav open={mobileOpen} onClose={closeMobile} marketing={marketing} />
    </header>
  );
}
