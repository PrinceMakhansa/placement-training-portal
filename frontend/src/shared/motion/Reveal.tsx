import { useRef, type ElementType, type ReactNode } from "react";
import { cn } from "@/shared/lib/utils";
import {
  gsap,
  prefersReducedMotion,
  useGSAP,
} from "@/shared/motion/gsap";

type RevealProps = {
  index?: number;
  as?: "div" | "section" | "header" | "li" | "article";
  className?: string;
  children: ReactNode;
};

export function Reveal({
  index = 0,
  as = "div",
  className,
  children,
}: RevealProps) {
  const Tag = as as ElementType;
  const ref = useRef<HTMLElement | null>(null);

  useGSAP(
    () => {
      const node = ref.current;
      if (!node || prefersReducedMotion()) {
        return;
      }

      gsap.fromTo(
        node,
        { autoAlpha: 0, y: 22 },
        {
          autoAlpha: 1,
          y: 0,
          duration: 0.72,
          delay: index * 0.06,
          ease: "power3.out",
          scrollTrigger: {
            trigger: node,
            start: "top 88%",
            once: true,
          },
        },
      );
    },
    { scope: ref, dependencies: [index] },
  );

  return (
    <Tag ref={ref} data-reveal className={cn(className)}>
      {children}
    </Tag>
  );
}
