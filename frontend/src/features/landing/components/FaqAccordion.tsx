import { Plus } from "@phosphor-icons/react";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/shared/ui/accordion";
import { Reveal } from "@/shared/motion/Reveal";
import { SectionHead } from "@/features/landing/components/SectionHead";

const FAQ_ITEMS = [
  {
    question: "Do I need an account?",
    answer:
      "No. Pick a nickname and your session lives in your browser. No email, no password, nothing to forget before the interview.",
  },
  {
    question: "How are coding questions scored?",
    answer:
      "Your code runs on a sandboxed public judge against the question's test cases. You get partial credit for every case that passes, with the expected output shown afterwards.",
  },
  {
    question: "What happens in strict mode?",
    answer:
      "The test locks to fullscreen, tab switches get logged and copy-paste is blocked inside the runner. Three violations flag the attempt, which keeps it off the leaderboard. It's deterrence, not surveillance — logs stay attached to your attempt only.",
  },
  {
    question: "Who writes the questions?",
    answer:
      "We seed the bank, and anyone can submit questions through the contribute page. A reviewer checks each one before it enters the pool. Spot a wrong answer? Flag it and a reviewer gets it.",
  },
  {
    question: "Can I see my past attempts?",
    answer:
      "Yes. Every attempt is saved to your session. Open the history tab to see your score, time taken, question-level breakdown and the correct answers for everything you got wrong.",
  },
  {
    question: "Is this really free?",
    answer:
      "Completely. This is a semester project, not a SaaS. No premium tier, no ads, no tracking beyond what's needed to keep your session alive.",
  },
];

export function FaqAccordion() {
  return (
    <section id="faq" className="mx-auto w-full max-w-[1120px] px-6 py-10">
      <SectionHead title="Questions, answered." />
      <Reveal index={1} className="max-w-[720px]">
        <Accordion type="single" collapsible>
          {FAQ_ITEMS.map((item) => (
            <AccordionItem
              key={item.question}
              value={item.question}
              className="border-b border-border first:border-t last:border-b"
            >
              <AccordionTrigger className="group items-center gap-5 rounded-none px-1 py-[22px] text-base font-medium leading-[1.4] hover:no-underline [&>svg]:hidden">
                {item.question}
                <span className="text-muted-foreground">
                  <Plus
                    weight="bold"
                    className="size-[18px] transition-transform duration-200 group-data-[state=open]:rotate-45"
                  />
                </span>
              </AccordionTrigger>
              <AccordionContent className="max-w-[60ch] px-1 pb-[22px] text-[14.5px] leading-[1.7] text-muted-foreground">
                <p>{item.answer}</p>
              </AccordionContent>
            </AccordionItem>
          ))}
        </Accordion>
      </Reveal>
    </section>
  );
}
