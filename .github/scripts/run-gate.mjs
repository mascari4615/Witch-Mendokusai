#!/usr/bin/env node
// run-gate.mjs — 관문 하나를 돌리되 <b>「못 쟀다」를 빨강으로 안 친다</b> (TASK-WM-324).
//
// ★ 왜: 관문 규율은 이미 말한다(domain-wm.md ④②) — 잴 것이 안 오면 0 을 초록·빨강 어느 쪽으로도
//   적지 말고 <b>CANNOT-RUN(exit 2)</b> 로 끝내라. 그런데 워크플로는 「0 아니면 실패」라
//   그 뜻이 CI 에서 통째로 뒤집혔다: 느린 기계에서 표본이 안 차면 <b>제품이 빨개진다</b>.
//   오늘만 두 번 그랬다(공평함 관문 표본 부족 · 매끄러움 관문 프레임 부족).
//
// ★ 왜 스텝마다가 아니라 여기인가: 스텝마다 `if ($code -eq 2)` 를 적으면 다음에 붙는 관문은
//   또 잊는다. 관문을 <b>부르는 길</b>을 하나로 두면 새 관문도 처음부터 옳게 돈다.
//
// 쓰는 법: node .github/scripts/run-gate.mjs .github/scripts/wm-threshold-audit.mjs [인자...]
// exit: 0 = 초록 <b>또는</b> 못 쟀다(경고) · 1 = 빨강 · 2 = 부를 것을 못 찾음

import { spawn } from 'node:child_process';
import { createServer } from 'node:net';
import { existsSync, readdirSync, statSync, rmSync } from 'node:fs';
import { tmpdir, homedir } from 'node:os';
import { join } from 'node:path';

const [target, ...rest] = process.argv.slice(2);

if (!target) {
	console.error('[run-gate] 부를 관문을 안 줬다: node run-gate.mjs <관문.mjs> [인자…]');
	process.exit(2);
}

if (existsSync(target) === false) {
	console.error(`[run-gate] 그런 관문이 없다: ${target}`);
	process.exit(2);
}

// ★ <b>지난 판이 흘린 무대를 치운다</b> (TASK-WM-388).
//   관문마다 무대(세계 한 벌 + 기억 파일)를 임시 폴더에 새로 짓는다 — 한 판이 백 MB 남짓이고
//   <b>아무도 안 치웠다</b>. 실측 2026-08-14: 임시 폴더에 `wm-*` 가 <b>1882개</b> 쌓여 있었고
//   그 자리에서 빌드가 「디스크 공간이 부족합니다」로 죽었다(관문이 개발을 멈춰 세운 것이다).
//   두 시간 지난 것만 지운다 — 지금 도는 다른 판의 무대를 뺏지 않으려고.
function sweepOldStages() {
	try {
		const bin = tmpdir();
		const tooOld = Date.now() - 2 * 60 * 60 * 1000;
		for (const name of readdirSync(bin)) {
			if (name.startsWith('wm-') === false) continue;

			const path = join(bin, name);
			try {
				if (statSync(path).mtimeMs > tooOld) continue;
				rmSync(path, { recursive: true, force: true });
			} catch { /* 남이 쓰는 중이거나 이미 없다 */ }
		}
	} catch { /* 못 치워도 관문은 돈다 */ }
}

sweepOldStages();

// ★ <b>빈 자리를 찾아 준다</b> (TASK-WM-403). 관문마다 기본 문 번호가 박혀 있어 두 가지가 났다:
//   ① 관문과 서버 시험이 <b>같은 번호</b>를 써서 서로를 죽였다(실측 2026-08-14: 시험 하나가 빨갰다가
//      다시 돌리니 초록 — 그때 관문이 같은 번호로 세계를 띄우고 있었다).
//   ② 윈도우가 <b>막아 둔 번호 구간</b>에 걸리면 「세계가 안 떴다」로 CANNOT-RUN 이 났다(여러 번).
//   그러니 여기서 <b>실제로 열어 보고</b> 비어 있는 자리를 골라 준다. 관문들이 옆 번호도 쓰므로(문+1, 문+2)
//   여덟 자리가 연달아 비어 있는 곳을 고른다. 밖에서 정해 줬으면 그 값을 그대로 쓴다.
async function freePort(howMany = 8) {
	for (let turn = 0; turn < 40; turn += 1) {
		const base = 5300 + Math.floor(Math.random() * 200) * 10;
		let allFree = true;
		for (let step = 0; step < howMany && allFree; step += 1) {
			allFree = await new Promise((done) => {
				const door = createServer();
				door.once('error', () => done(false));
				door.listen(base + step, '127.0.0.1', () => door.close(() => done(true)));
			});
		}

		if (allFree)
			return base;
	}

	return 0;
}

if (process.env.WM_SMOKE_PORT === undefined) {
	const base = await freePort();
	if (base > 0) {
		process.env.WM_SMOKE_PORT = String(base);
		console.log(`[run-gate] 빈 문 ${base}~${base + 7} 을 골랐다`);
	}
}

// ★ <b>이 기계에도 브라우저가 있으면 쓴다</b> (TASK-WM-393).
//   브라우저 관문은 여태 CI 에서만 돌았다(`WM_PLAYWRIGHT_ROOT` 가 없으면 CANNOT-RUN) —
//   그래서 국경을 여섯 판 고치는 동안 <b>진짜 창으로는 한 번도 안 봤다</b>(WM-390 의 사고).
//   집에 깔아 둔 자리를 기본값으로 삼는다: `~/.wm-playwright` (없으면 예전처럼 CANNOT-RUN).
if (process.env.WM_PLAYWRIGHT_ROOT === undefined) {
	const athome = join(homedir(), '.wm-playwright');
	if (existsSync(join(athome, 'node_modules', 'playwright'))) {
		process.env.WM_PLAYWRIGHT_ROOT = athome;
		console.log(`[run-gate] 이 기계의 브라우저를 쓴다 — ${athome}`);
	}
}

const child = spawn(process.execPath, [target, ...rest], { stdio: 'inherit' });

child.on('error', (error) => {
	console.error(`[run-gate] 못 돌렸다 — ${error.message}`);
	process.exit(2);
});

child.on('close', (code) => {
	if (code === 2) {
		// ⚠ 「못 쟀다」는 제품 소식이 아니다 — 그날의 기계 사정이다. 눈에 보이게 남기되 안 세운다.
		console.log(`::warning::${target} 를 이번 판에서는 못 쟀다 (CANNOT-RUN) — 빨강 아님`);
		process.exit(0);
	}

	process.exit(code ?? 1);
});
