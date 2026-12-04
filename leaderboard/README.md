# Chiikawa Merge 랭킹

Unity Editor의 **Tools > Chiikawa Merge > Ranking Server**에서 로컬 주소를 선택하고 **로컬 D1 준비 및 Worker 시작**을 누른다. Node.js 24와 npm이 PATH에 있어야 한다. 최초 실행은 npm ci로 잠긴 버전의 Wrangler를 설치한다. 연결 확인 후 TitleScene에서 Play한다. Play Mode 서버를 운영으로 선택하면 실제 플레이어와 점수가 운영 DB에 기록된다. 연결 확인 버튼은 읽기 전용이다.

CLI에서도 이 폴더에서 실행할 수 있다.

```sh
npm ci
npm test
npm run db:local
npm run dev
```

## itch.io 운영 배포

1. 이 폴더에서 `npx wrangler login`, `npx wrangler d1 create chiikawa-ranking`을 실행한다. 반환된 실제 database_id를 보관한다.
2. `wrangler.jsonc`를 `wrangler.production.jsonc`로 복사한다. Worker의 name, D1의 database_name과 database_id를 운영값으로 바꾼다. ALLOWED_ORIGINS에는 실제 itch.io 게임 iframe 안에서 확인한 `location.origin`을 입력한다. 여러 주소는 쉼표로 구분한다. 등록은 관리자 CLI로 수행하고 자격 증명은 Unity에 넣지 않는다.
3. 아래 명령으로 운영 DB를 초기화하고 Worker를 배포한다.
4. Editor 메뉴에서 배포된 Worker의 HTTPS 기본 주소를 저장하고 연결을 확인한다. Unity Web 빌드의 index.html이 ZIP 루트에 오도록 묶어 itch.io HTML 게임에 업로드한다. 실제 프레임에서 등록·재접속·게임 종료·추가 로드를 확인한다.

```sh
npx wrangler d1 migrations apply DB --remote --config wrangler.production.jsonc
npx wrangler deploy --config wrangler.production.jsonc
```

동점은 등록 ID가 큰 플레이어부터 정렬한다. 닉네임은 중복 가능하고 1~16자다. 브라우저의 익명 인증 토큰으로 본인 기록을 변경하며 D1은 토큰 해시를 보관한다. 사이트 데이터를 지우면 새 플레이어가 된다. 점수는 클라이언트가 계산하므로 서버가 플레이 자체를 검증하지는 않는다. 미전송 점수 중 최고값은 같은 환경에서 랭킹을 다시 열 때 재전송한다.
