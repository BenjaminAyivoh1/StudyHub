// Run with: node --test tests/web/
const test = require("node:test");
const assert = require("node:assert/strict");
const { parseQuizText } = require("../../src/StudyHub.Api/wwwroot/quiz-paste.js");

const SAMPLE = `1. Which scheduler can starve long jobs?
A) Round robin
B) Shortest job first
C) First come, first served
D) Lottery
Answer: B
Time: 30

2. What does ACID stand for?
A) Atomicity, Consistency, Isolation, Durability
B) Access, Control, Index, Data
Answer: A`;

test("parses numbered questions with options, answers and time", () => {
  const questions = parseQuizText(SAMPLE);
  assert.equal(questions.length, 2);
  assert.deepEqual(questions[0], {
    text: "Which scheduler can starve long jobs?",
    options: ["Round robin", "Shortest job first", "First come, first served", "Lottery"],
    correctIndex: 1,
    seconds: 30,
  });
  assert.equal(questions[1].text, "What does ACID stand for?");
  assert.equal(questions[1].correctIndex, 0);
});

test("defaults the time to 20 seconds when no Time line is given", () => {
  const [question] = parseQuizText("Capital of Ghana?\nA) Accra\nB) Kumasi\nAnswer: A");
  assert.equal(question.seconds, 20);
});

test("joins a question that wraps over several lines", () => {
  const [question] = parseQuizText("Which layer routes packets\nbetween networks?\nA) Transport\nB) Network\nAnswer: B");
  assert.equal(question.text, "Which layer routes packets between networks?");
});

test("accepts Windows line endings and extra blank lines", () => {
  const pasted = "Q: Pick one\r\nA) Yes\r\nB) No\r\nAnswer: a\r\n\r\n\r\n\r\nQ: Pick two\r\nA) One\r\nB) Two\r\nAnswer: B\r\n";
  const questions = parseQuizText(pasted);
  assert.equal(questions.length, 2);
  assert.equal(questions[0].correctIndex, 0);
  assert.equal(questions[1].correctIndex, 1);
});

test("reports the question number when the answer letter is missing", () => {
  assert.throws(
    () => parseQuizText("Q one?\nA) Yes\nB) No\nAnswer: A\n\nQ two?\nA) Yes\nB) No"),
    /Question 2: add an "Answer:" line/
  );
});

test("reports an answer that is not one of the options", () => {
  assert.throws(
    () => parseQuizText("Pick one?\nA) Yes\nB) No\nAnswer: C"),
    /Question 1: the answer "C" is not one of the answers given/
  );
});

test("rejects answers out of order", () => {
  assert.throws(
    () => parseQuizText("Pick one?\nA) Yes\nC) No\nAnswer: A"),
    /answers must be in order A, B, C, D/
  );
});

test("rejects a time that is not offered in the editor", () => {
  assert.throws(
    () => parseQuizText("Pick one?\nA) Yes\nB) No\nAnswer: A\nTime: 15"),
    /time must be one of 10, 20, 30, 45, 60 seconds/
  );
});

test("rejects a question with fewer than two answers", () => {
  assert.throws(
    () => parseQuizText("Pick one?\nA) Yes\nAnswer: A"),
    /give at least two answers/
  );
});

test("rejects a line it does not understand", () => {
  assert.throws(
    () => parseQuizText("Pick one?\nA) Yes\nB) No\nAnswer: A\nHint: think about it"),
    /the line "Hint: think about it" is not understood/
  );
});

test("rejects empty input", () => {
  assert.throws(() => parseQuizText("   \n  "), /Paste at least one question/);
});
