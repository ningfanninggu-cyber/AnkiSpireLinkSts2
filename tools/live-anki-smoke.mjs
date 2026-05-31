#!/usr/bin/env node

const SMOKE_PREFIX = 'AnkiSpireLinkSts2 Smoke';
const deck = `${SMOKE_PREFIX} ${Date.now()}`;

async function invoke(action, params = {}) {
  const response = await fetch('http://127.0.0.1:8765', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ action, version: 6, params })
  });

  const json = await response.json();
  if (json.error !== null && json.error !== undefined) {
    throw new Error(`${action}: ${json.error}`);
  }

  return json.result;
}

async function waitForCurrentCard() {
  for (let attempt = 0; attempt < 40; attempt += 1) {
    const card = await invoke('guiCurrentCard');
    if (card && Number(card.cardId) > 0) {
      return card;
    }

    await delay(250);
  }

  throw new Error('Timed out waiting for guiCurrentCard.');
}

async function delay(milliseconds) {
  return new Promise(resolve => setTimeout(resolve, milliseconds));
}

async function runSmoke() {
  await invoke('createDeck', { deck });

  const noteId = await invoke('addNote', {
    note: {
      deckName: deck,
      modelName: 'Basic',
      fields: {
        Front: `AnkiSpireLinkSts2 live smoke ${new Date().toISOString()}`,
        Back: 'ok'
      },
      options: { allowDuplicate: false },
      tags: ['ankispirelinksts2-smoke']
    }
  });

  const cardIds = await invoke('findCards', { query: `nid:${noteId}` });
  await invoke('guiDeckReview', { name: deck });

  const card = await waitForCurrentCard();
  await invoke('guiShowAnswer');
  await invoke('guiAnswerCard', { ease: 3 });
  await delay(500);

  const reviews = await invoke('getReviewsOfCards', { cards: [card.cardId] });
  const latest = (reviews[String(card.cardId)] || []).at(-1);
  if (!latest || latest.ease !== 3) {
    throw new Error(`Expected latest smoke review ease 3, got ${JSON.stringify(latest)}.`);
  }

  console.log(JSON.stringify({
    ok: true,
    deck,
    noteId,
    cardIds,
    cardId: card.cardId,
    latestEase: latest.ease
  }));
}

async function cleanup() {
  if (!deck.startsWith(SMOKE_PREFIX)) {
    throw new Error(`Refusing to delete non-smoke deck ${deck}.`);
  }

  await invoke('deleteDecks', { decks: [deck], cardsToo: true });
  console.log(JSON.stringify({ cleanup: true, deck }));
}

let failed = false;
try {
  await runSmoke();
} catch (error) {
  failed = true;
  console.error(JSON.stringify({
    ok: false,
    deck,
    error: String(error?.message || error)
  }));
} finally {
  try {
    await cleanup();
  } catch (error) {
    failed = true;
    console.error(JSON.stringify({
      cleanup: false,
      deck,
      error: String(error?.message || error)
    }));
  }
}

if (failed) {
  process.exitCode = 1;
}
