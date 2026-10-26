import { Minus, Plus } from "@phosphor-icons/react";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/shared/ui/accordion";
import { Reveal } from "@/shared/motion/Reveal";

const FAQ_ITEMS = [
  {
    question: "Do I need an account?",
    answer:
      "No. Pick a nickname and you are in. A session token is stored in your browser, so there is no email, no password and nothing to verify.",
  },
  {
    question: "How are coding questions scored?",
    answer:
      "Your code runs in a sandbox against every test case, including hidden ones. You get partial credit: pass 4 of 5 and you score 0.80. MCQs are simply 0 or 1.",
  },
  {
    question: "What happens in strict mode?",
    answer:
      "The test goes fullscreen. Tab switches, copying and pasting are detected and logged. Three violations flag the attempt and it is excluded from the leaderboard.",
  },
  {
    question: "Who writes the questions?",
    answer:
      "A seeded bank to start, plus the community. Anyone can submit a question; it is reviewed before it enters the bank, and any question can be flagged if it is wrong.",
  },
  {
    question: "Can I see my past attempts?",
    answer:
      "Yes. Attempts are tied to your session, so they are there when you come back on the same browser.",
  },
  {
    question: "Is this really free?",
    answer:
      "Yes. It is a semester project built by two students. No pricing, no ads, nothing to pay for.",
  },
];

export function FaqAccordion() {
  return (
    <section id="faq" className="border-t border-border">
      <div className="mx-auto flex w-full max-w-[1200px] flex-col gap-10 px-5 py-16 sm:px-8 lg:flex-row lg:items-start lg:gap-[72px] lg:py-24">
        <div className="max-w-[400px] flex-1">
          <Reveal>
            <p className="font-mono text-[13px] text-primary">FAQ</p>
          </Reveal>
          <Reveal index={1}>
            <h2 className="mt-3 font-serif text-[clamp(38px,4.8vw,64px)] leading-none tracking-[-0.02em]">
              Questions, answered.
            </h2>
          </Reveal>
        </div>

        <Reveal index={1} className="min-w-0 flex-[2] border-t border-foreground">
          <Accordion type="single" collapsible defaultValue={FAQ_ITEMS[0].question}>
            {FAQ_ITEMS.map((item) => (
              <AccordionItem
                key={item.question}
                value={item.question}
                className="border-b border-border"
              >
                <AccordionTrigger className="group min-h-11 items-center gap-5 rounded-none py-[22px] font-serif text-[clamp(22px,2.4vw,27px)] font-normal leading-[1.2] hover:text-foreground [&>svg]:hidden">
                  <span className="flex-1 text-left">{item.question}</span>
                  <span className="text-primary" aria-hidden>
                    <Plus
                      weight="bold"
                      className="size-5 group-data-[state=open]:hidden"
                    />
                    <Minus
                      weight="bold"
                      className="hidden size-5 group-data-[state=open]:block"
                    />
                  </span>
                </AccordionTrigger>
                <AccordionContent className="max-w-[600px] pb-6 pr-12 text-[16.5px] leading-[1.65] text-body">
                  <p>{item.answer}</p>
                </AccordionContent>
              </AccordionItem>
            ))}
          </Accordion>
        </Reveal>
      </div>
    </section>
  );
}
