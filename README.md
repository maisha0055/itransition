# iTransition Internship — Assignments 1, 2, and 3

Registered email: `jannatulbushramaisha713@gmail.com`

---

## Task 1 — Longest Common Substring (JavaScript)

- **File:** `lcs.js` (127 bytes)
- **Run locally:**
  ```bash
  node lcs.js ABCDEFZ WBCDXYZ
  ```
- **Test cases:**
  ```bash
  node lcs.js
  node lcs.js ABCDEFZ WBCDXYZ
  node lcs.js 132 12332 12312
  node lcs.js ABCDEFGH ABCDEFG ABCEDF ABCED
  node lcs.js ABCDEFGH ABCDEFG ABCDEF ABCDE
  node lcs.js ABCDEFGH ABCDEFG ABCDEF ABCDE EDCBA
  node lcs.js ABCDEFGH 1234
  node lcs.js ABCQEFDEFGHIJ BCXEFGYZBCDEWEFGHU
  ```
- **Discord submission (`#submit-1-2-3`):**
  Upload `lcs.js` and send:
  ```text
  !task1 jannatulbushramaisha713@gmail.com
  ```

---

## Task 2 — SHA3-256 File Processing (C#)

- **Project:** `Task2Sha3/` (`Task2Sha3.csproj`, `Sha3_256.cs`, `Program.cs`)
- **Input folder:** `task2/` (256 binary `.data` files)
- **Output file:** `task2-result.txt`
- **Run locally:**
  ```bash
  ~/.dotnet/dotnet run --project Task2Sha3
  ```
- **Independent verification (Python 3):**
  ```bash
  python3 -c '
  import hashlib, math, os
  files = sorted(f for f in os.listdir("task2") if not f.startswith("."))
  items = sorted(
      (math.prod(int(c, 16) + 1 for c in h), h)
      for h in (hashlib.sha3_256(open(os.path.join("task2", f), "rb").read()).hexdigest() for f in files)
  )
  combined = "".join(h for _, h in items) + "jannatulbushramaisha713@gmail.com"
  print(hashlib.sha3_256(combined.encode()).hexdigest())
  '
  ```
- **Verified final hash:**
  `de264119ce007ca5937db229ae7c0a0fc7ef3c406681b5182c92131a0e902df0`
- **Discord submission (`#submit-1-2-3`):**
  ```text
  !task2 jannatulbushramaisha713@gmail.com de264119ce007ca5937db229ae7c0a0fc7ef3c406681b5182c92131a0e902df0
  ```

---

## Task 3 — LCM HTTP Web Method (C# / ASP.NET Core)

- **Project:** `Task3Lcm/` (`Task3Lcm.csproj`, `Program.cs`, `Dockerfile`)
- **Endpoint:** `GET /jannatulbushramaisha713_gmail_com?x={}&y={}`
- **Natural-number interpretation:** Positive integers `{1, 2, 3, ...}`. Zero (`0`), negative numbers, decimals, non-digits, and missing parameters return `NaN` with `Content-Type: text/plain`.
- **Overflow handling:** Uses `System.Numerics.BigInteger` for both parsing and `LCM(x, y) = |x * y| / GCD(x, y)`.

### Run locally
```bash
PORT=5080 ~/.dotnet/dotnet run --project Task3Lcm
```

### Test locally
```bash
curl "http://127.0.0.1:5080/jannatulbushramaisha713_gmail_com?x=12&y=18"   # 36
curl "http://127.0.0.1:5080/jannatulbushramaisha713_gmail_com?x=5&y=10"    # 10
curl "http://127.0.0.1:5080/jannatulbushramaisha713_gmail_com?x=7&y=3"     # 21
curl "http://127.0.0.1:5080/jannatulbushramaisha713_gmail_com?x=1&y=100"   # 100
curl "http://127.0.0.1:5080/jannatulbushramaisha713_gmail_com?x=0&y=5"     # NaN
curl "http://127.0.0.1:5080/jannatulbushramaisha713_gmail_com?x=-5&y=10"   # NaN
curl "http://127.0.0.1:5080/jannatulbushramaisha713_gmail_com?x=abc&y=10"  # NaN
curl "http://127.0.0.1:5080/jannatulbushramaisha713_gmail_com?x=5&y="      # NaN
curl "http://127.0.0.1:5080/jannatulbushramaisha713_gmail_com?x=2.5&y=5"   # NaN
```

### Deployment & Wake-Up
1. Push this folder (or `Task3Lcm/`) to a GitHub repo and deploy on **Render** (free Web Service using Docker, pointing to `Task3Lcm/Dockerfile`) or **Fly.io** / **Railway** / **Koyeb**.
2. Before submitting (and before each re-submission), wake up the free-tier server by visiting or curling your deployed URL:
   ```bash
   curl "https://YOUR_DEPLOYED_URL/jannatulbushramaisha713_gmail_com?x=12&y=18"
   ```
3. Verify it returns `36` with `text/plain`, then submit in `#submit-1-2-3`:
   ```text
   !task3 jannatulbushramaisha713@gmail.com https://YOUR_DEPLOYED_URL/jannatulbushramaisha713_gmail_com?x={}&y={}
   ```

---

## Task 4 — Generalized Rock-Paper-Scissors with HMAC-SHA256 (C# / ASP.NET Core)

- **Web Project:** `Task4Rps/`
  - `Program.cs`: Minimal API endpoints (`/api/game/round/start`, `/api/game/round/play`, `/api/game/verify`, `/api/settings`, `/api/settings/random-name`, `/health`) + ASP.NET Core Session middleware.
  - `Services/GameRulesService.cs`: Dynamic circular rule (`(N - 1) / 2`), move validation (odd count >= 3, non-empty, case-insensitive uniqueness), curated random move name generator.
  - `Services/HmacCommitmentService.cs`: `RandomNumberGenerator` 256-bit secret key, `HMACSHA256`, canonical message, `CryptographicOperations.FixedTimeEquals`.
  - `Services/GameSessionService.cs`: Per-browser-session round & settings state, single-resolution enforcement.
  - `wwwroot/`: Bootstrap 5 responsive UI (`index.html`, `css/site.css`, `js/app.js`) with drag-and-drop Settings modal.
  - `Dockerfile`: Production container build for free cloud deployment (e.g. Render).
- **Test Project:** `Task4Rps.Tests/` (`GameTests.cs`, `TestSession.cs`)

### Run locally
```bash
PORT=5084 ~/.dotnet/dotnet run --project Task4Rps
```
Then open `http://127.0.0.1:5084` in your browser.

### Build & run automated tests
```bash
~/.dotnet/dotnet build Task4Rps
~/.dotnet/dotnet run --project Task4Rps.Tests
```

### Deploy to Render (Free)
1. Push your updated repository (`git add . && git commit -m "Add Task 4 RPS" && git push`).
2. In Render: **New +** → **Web Service** → select your GitHub repo.
3. Set **Language / Runtime** to **Docker**, **Root Directory** to `Task4Rps`, **Instance Type** to **Free**, and leave Start Command / Environment Variables blank.
4. Click **Deploy Web Service** and test the live URL in your browser.

