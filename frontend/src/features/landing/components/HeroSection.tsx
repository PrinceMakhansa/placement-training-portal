import { useNavigate } from "react-router-dom";
import { Reveal } from "@/shared/motion/Reveal";
import { cn } from "@/shared/lib/utils";
import {
  ALL_TOPICS,
  TOPIC_LABEL,
  topicPastelClasses,
  type Topic,
} from "@/shared/lib/topics";
import { LandingButton } from "@/features/landing/components/LandingButton";
import { PreviewWindow } from "@/features/landing/components/PreviewWindow";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

const HERO_TOPICS: Topic[] = ALL_TOPICS.filter((topic) => topic !== "verbal");

export function HeroSection() {
  const status = useSessionStore((state) => state.status);
  const openModal = useSessionStore((state) => state.openModal);
  const navigate = useNavigate();

  function handleStartPracticing() {
    if (status === "authenticated") {
      navigate("/tests");
    } else {
      openModal();
    }
  }
  return (
    <header
      id="top"
      className="mx-auto grid w-full max-w-[1120px] grid-cols-[1.1fr_0.9fr] items-center gap-x-[72px] px-6 pt-[104px] pb-[112px] max-[940px]:grid-cols-1 max-[940px]:gap-y-12 max-[940px]:pt-[72px] max-[940px]:pb-20"
    >
      <div>
        <Reveal
          index={0}
          className="mb-[22px] font-mono text-xs uppercase tracking-[0.12em] text-muted-foreground"
        >
          Placement practice, without the panic
        </Reveal>
        <Reveal index={1}>
          <h1 className="mb-6 max-w-[15ch] font-serif text-[clamp(38px,4.6vw,58px)] font-medium leading-[1.08] tracking-[-0.03em] text-foreground">
            Get placement-ready, <em>one practice test</em> at a time.
          </h1>
        </Reveal>
        <Reveal index={2}>
          <p className="mb-[26px] max-w-[46ch] text-[16.5px] text-muted-foreground">
            Timed tests, coding problems, mock interviews and a live leaderboard —
            with one question a day to keep the habit alive.
          </p>
        </Reveal>
        <Reveal index={3} className="mb-[34px] flex flex-wrap gap-2">
          {HERO_TOPICS.map((topic) => {
            const pastel = topicPastelClasses(topic);
            return (
              <span
                key={topic}
                className={cn(
                  "rounded-full px-3 py-[5px] font-mono text-[11.5px] font-medium uppercase tracking-[0.04em]",
                  pastel.bg,
                  pastel.fg,
                )}
              >
                {TOPIC_LABEL[topic]}
              </span>
            );
          })}
        </Reveal>
        <Reveal index={4} className="flex flex-wrap gap-3">
          <LandingButton onClick={handleStartPracticing}>Start practicing</LandingButton>
          <LandingButton href="#inside" quiet>
            Look inside
          </LandingButton>
        </Reveal>
      </div>
      <Reveal index={3}>
        <PreviewWindow />
      </Reveal>
    </header>
  );
}
