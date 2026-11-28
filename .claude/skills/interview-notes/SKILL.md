---
name: interview-notes
description: Use after finish-slice, or when asked to prepare for the interview. Appends likely interview questions with short answers about the code just written to docs/interview-notes.md (git-ignored).
---

# Interview notes

Append to `docs/interview-notes.md` (create it if missing; it must stay git-ignored. Add
`docs/interview-notes.md` to `.gitignore` if it is not there).

Format for the slice just finished:

## <Slice name>
1. **Question** an interviewer for a .NET developer role would likely ask about this code
   (why this design, what trade-off, what happens under load or failure, which alternative was rejected).
   **Answer** in 2–4 plain sentences, naming the file or class it refers to.
   (3–5 questions)

**Gotcha:** one thing a reviewer might criticise, and how to defend it or what the fix would be.

**Say it in one line:** a single sentence summarising the slice for the interview.

Keep it short. No code blocks longer than 5 lines.
