import { useEffect, useRef, useState, type ElementType, type ReactNode } from "react";
import { cn } from "@/shared/lib/utils";

type RevealProps = {
  index?: number;
  as?: "div" | "section" | "header" | "li";
  className?: string;
  children: ReactNode;
};

function prefersReducedMotion() {
  return (
    typeof window !== "undefined" &&
    window.matchMedia("(prefers-reduced-motion: reduce)").matches
  );
}

export function Reveal({
  index = 0,
  as = "div",
  className,
  children,
}: RevealProps) {
  const Tag = as as ElementType;
  const ref = useRef<HTMLElement | null>(null);
  const [reduced] = useState(prefersReducedMotion);
  const [entered, setEntered] = useState(false);

  useEffect(() => {
    if (reduced) {
      return;
    }

    const node = ref.current;
    if (!node) {
      return;
    }

    const observer = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          if (entry.isIntersecting) {
            setEntered(true);
            observer.disconnect();
          }
        }
      },
      { threshold: 0.12 },
    );

    observer.observe(node);

    return () => observer.disconnect();
  }, [reduced]);

  const visible = reduced || entered;

  return (
    <Tag
      ref={ref}
      data-reveal
      className={cn(className)}
      style={{
        opacity: visible ? 1 : 0,
        transform: visible ? "translateY(0)" : "translateY(12px)",
        transition: reduced
          ? "none"
          : "opacity 600ms cubic-bezier(0.16, 1, 0.3, 1), transform 600ms cubic-bezier(0.16, 1, 0.3, 1)",
        transitionDelay: reduced ? "0ms" : `${index * 80}ms`,
      }}
    >
      {children}
    </Tag>
  );
}
