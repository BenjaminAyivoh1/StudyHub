// Turns pasted text into quiz questions. Pure functions only, so the same file
// runs in the browser (loaded before quiz.js) and in Node tests.
//
// Format, with blank lines between questions:
//
//   1. Which scheduler can starve long jobs?
//   A) Round robin
//   B) Shortest job first
//   C) First come, first served
//   D) Lottery
//   Answer: B
//   Time: 30
//
// The question number, "Time" line and wrapped question text are optional.
// The "Answer" line is required and must name one of the options.

(function (root) {
  const LETTERS = ["A", "B", "C", "D"];
  const SECONDS = [10, 20, 30, 45, 60];
  const DEFAULT_SECONDS = 20;
  const MAX_QUESTION = 500;
  const MAX_OPTION = 200;

  function parseQuizText(source) {
    const text = String(source || "").replace(/\r\n?/g, "\n").trim();
    if (!text) throw new Error("Paste at least one question first.");

    const blocks = text.split(/\n\s*\n/).map((block) => block.trim()).filter(Boolean);
    return blocks.map((block, index) => parseBlock(block, index + 1));
  }

  function parseBlock(block, number) {
    const label = `Question ${number}`;
    const lines = block.split("\n").map((line) => line.trim()).filter(Boolean);

    const questionLines = [];
    const options = [];
    let answer = null;
    let seconds = DEFAULT_SECONDS;

    for (const line of lines) {
      const option = line.match(/^([A-Za-z])[.)]\s*(.*)$/);
      const answerLine = line.match(/^answer\s*[:-]\s*([A-Za-z])$/i);
      const timeLine = line.match(/^time\s*[:-]\s*(\d+)$/i);

      if (option && !answer) {
        options.push({ letter: option[1].toUpperCase(), text: option[2].trim() });
      } else if (answerLine) {
        answer = answerLine[1].toUpperCase();
      } else if (timeLine) {
        seconds = Number(timeLine[1]);
      } else if (options.length === 0) {
        questionLines.push(line);
      } else {
        throw new Error(`${label}: the line "${line}" is not understood. Use A), B), C), D), Answer: and Time:.`);
      }
    }

    // Remove a leading "1." / "1)" / "Q1:" / "Question 1:" from the first line.
    if (questionLines.length) {
      questionLines[0] = questionLines[0]
        .replace(/^(?:question\s*)?\d+\s*[.):]\s*/i, "")
        .replace(/^q\s*[:.)]\s*/i, "");
    }
    const questionText = questionLines.join(" ").trim();

    if (questionText.length < 3) throw new Error(`${label}: the question text is missing.`);
    if (questionText.length > MAX_QUESTION) throw new Error(`${label}: the question is longer than ${MAX_QUESTION} characters.`);

    if (options.length < 2) throw new Error(`${label}: give at least two answers, as A) and B).`);
    options.forEach((option, i) => {
      if (option.letter !== LETTERS[i]) {
        throw new Error(`${label}: answers must be in order A, B, C, D. Found ${option.letter} where ${LETTERS[i]} was expected.`);
      }
      if (option.text.length === 0) throw new Error(`${label}: answer ${option.letter} is empty.`);
      if (option.text.length > MAX_OPTION) throw new Error(`${label}: answer ${option.letter} is longer than ${MAX_OPTION} characters.`);
    });

    if (!answer) throw new Error(`${label}: add an "Answer:" line with the correct letter.`);
    const correctIndex = LETTERS.indexOf(answer);
    if (correctIndex < 0 || correctIndex >= options.length) {
      throw new Error(`${label}: the answer "${answer}" is not one of the answers given.`);
    }

    if (!SECONDS.includes(seconds)) {
      throw new Error(`${label}: time must be one of ${SECONDS.join(", ")} seconds.`);
    }

    return {
      text: questionText,
      options: options.map((option) => option.text),
      correctIndex,
      seconds,
    };
  }

  const api = { parseQuizText };
  if (typeof module !== "undefined" && module.exports) module.exports = api;
  root.parseQuizText = parseQuizText;
})(typeof globalThis !== "undefined" ? globalThis : this);
