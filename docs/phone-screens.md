# Bounce King 휴대폰 화면 대응

2026년 12월 13일 기준으로 제조사 사양에서 **서로 다른 패널 해상도 44개**를 추렸다. 한 기기에 내부 화면과 커버 화면이 있는 경우 각각 확인했다. 표의 모델명은 해상도마다 예시를 보여 준다. 실제 앱은 모델명과 무관하게 화면 크기와 운영체제가 알려 주는 안전 영역을 읽는다.

## 어떤 크기를 우선했나

[국내 모바일 웹 통계](https://gs.statcounter.com/screen-resolution-stats/mobile/south-korea/2026)와 [세계 모바일 웹 통계](https://gs.statcounter.com/screen-resolution-stats/mobile/worldwide/#monthly-202611-202611-bar)에 자주 등장하는 화면 크기부터 선정했다. [국내 스마트폰 시장 자료](https://counterpointresearch.com/ko/insights/korea-smartphone-market-share-quarterly-data)를 참고해 갤럭시와 아이폰의 여러 세대를 포함하고 폴더블, 보급형, 해외 제조사로 범위를 넓혔다.

| 웹 통계 표본 | 상위 여섯 크기 | 합계 |
| --- | --- | ---: |
| 한국 2026년 10월 | 414×896, 384×832, 360×780, 412×892, 390×844, 375×667 | 62.76% |
| 세계 2026년 11월 | 414×896, 360×800, 384×832, 390×844, 393×873, 360×780 | 40.03% |

웹 통계는 브라우저가 보고한 화면 크기별 사용 비중이다. 이 수치로 개별 기종의 판매량이나 게임 호환 비율을 추정할 수 없다. 웹 통계에서 중복을 제외한 8개 크기는 패널 해상도와 별도로 검사했다.

## 화면이 달라질 때

- **짧거나 넓은 화면**에서는 노트의 줄을 양쪽 끝까지 이어 그린다. 펼친 폴더블에서는 연필선 두 개로 공이 튕기는 좌우 경계를 표시한다. 이동과 점프 버튼은 각 손이 닿는 쪽으로 옮긴다.
- **긴 화면**에서는 공과 발판의 모양을 유지한 채 위쪽 발판을 더 보여 준다. 화면 아래로 떨어질 때의 판정은 유지한다.
- **카메라 구멍과 내비게이션**에 맞춰 조작 버튼과 터치 영역을 함께 옮긴다. 접거나 펼쳐 창이 바뀌면 다음 입력 전에 다시 배치한다. 노트와 결과창의 음영은 앱 화면 끝까지 채운다.

## 제조사별 확인 자료

세로로 들었을 때의 가로×세로 픽셀이다. 높이 배수는 세로를 가로로 나눈 값이다. 링크는 해당 모델의 제조사 자료로 연결된다.

| 패널 해상도 | 높이 배수 | 대표 모델 |
| --- | ---: | --- |
| 2076×2152 | 1.037 | [Pixel 10 Pro Fold 내부](https://store.google.com/product/pixel_10_pro_fold_specs?hl=en-US) |
| 1968×2184 | 1.110 | [Galaxy Z Fold7 내부](https://news.samsung.com/global/samsung-galaxy-z-fold7-raising-the-bar-for-smartphones) |
| 2256×2504 | 1.110 | [Galaxy Z Fold8 Ultra 내부](https://news.samsung.com/global/samsung-galaxy-z-fold8-ultra-fold8-and-flip8foldables-perfected-for-every-way-of-living) |
| 1856×2160 | 1.164 | [Galaxy Z Fold6 내부](https://news.samsung.com/global/samsung-galaxy-z-fold-6-and-z-flip-6-elevate-galaxy-ai-to-new-heights) |
| 1812×2176 | 1.201 | [Galaxy Z Fold5 내부](https://news.samsung.com/ca/announcing-the-new-samsung-galaxy-z-flip5-and-galaxy-z-fold5-delivering-flexibility-and-versatility) |
| 1848×2448 | 1.325 | [Galaxy Z Fold8 내부](https://news.samsung.com/global/samsung-galaxy-z-fold8-ultra-fold8-and-flip8foldables-perfected-for-every-way-of-living) |
| 1248×1972 | 1.580 | [Galaxy Z Fold8 외부](https://news.samsung.com/global/samsung-galaxy-z-fold8-ultra-fold8-and-flip8foldables-perfected-for-every-way-of-living) |
| 640×1136 | 1.775 | [iPhone SE 1세대](https://support.apple.com/en-sa/112005) |
| 1080×1920 | 1.778 | [iPhone 8 Plus](https://support.apple.com/en-us/111950) |
| 750×1334 | 1.779 | [iPhone SE 3세대](https://support.apple.com/en-lamr/111866) |
| 1440×2960 | 2.056 | [Galaxy S8](https://www.samsung.com/us/business/support/owners/product/galaxy-s8-us-cellular/) |
| 1440×3040 | 2.111 | [Galaxy S10](https://www.samsung.com/us/business/support/owners/product/galaxy-s10-unlocked/) |
| 1440×3088 | 2.144 | [Galaxy S23 Ultra](https://www.samsung.com/ae/business/smartphones/galaxy-s/galaxy-s23-ultra-sky-blue-256gb-sm-s918blbcmea/) |
| 1284×2778 | 2.164 | [iPhone 14 Plus](https://support.apple.com/en-us/111854) |
| 1170×2532 | 2.164 | [iPhone 13](https://support.apple.com/en-us/111872) |
| 828×1792 | 2.164 | [iPhone 11](https://support.apple.com/en-mide/111865) |
| 1125×2436 | 2.165 | [iPhone X](https://support.apple.com/en-bn/111864) |
| 1080×2340 | 2.167 | [iPhone 13 mini](https://support.apple.com/en-asia/111873), [Galaxy A16 5G](https://www.samsung.com/uk/business/smartphones/galaxy-a/galaxy-a16-5g-light-green-128gb-sm-a166blgdeub/) |
| 1440×3120 | 2.167 | [Galaxy S24+ · S24 Ultra](https://www.samsung.com/ae/support/mobile-devices/what-are-the-sizes-and-the-resolution-of-the-new-s24-series/) |
| 1290×2796 | 2.167 | [iPhone 15 Pro Max](https://support.apple.com/en-us/111828) |
| 1179×2556 | 2.168 | [iPhone 15](https://support.apple.com/en-mide/111831) |
| 1260×2736 | 2.171 | [iPhone Air](https://www.apple.com/iphone-air/specs/) |
| 1320×2868 | 2.173 | [iPhone 17 Pro Max](https://support.apple.com/en-us/125091) |
| 1206×2622 | 2.174 | [iPhone 17](https://www.apple.com/kr/iphone-17/specs/) |
| 1280×2800 | 2.188 | [HONOR Magic7 Pro](https://www.honor.com/global/phones/honor-magic7-pro/spec/) |
| 1080×2364 | 2.189 | [Pixel 10 Pro Fold 외부](https://store.google.com/product/pixel_10_pro_fold_specs?hl=en-US) |
| 1440×3168 | 2.200 | [OnePlus 13](https://www.oneplus.com/global/13/specs) |
| 1080×2392 | 2.215 | [vivo V50](https://www.vivo.com/en/products/param/v50) |
| 720×1600 | 2.222 | [Galaxy A06](https://images.samsung.com/is/content/samsung/assets/global/ir/docs/2026_3Q_Interim_Report.pdf#page=172) |
| 1080×2400 | 2.222 | [Galaxy S20 FE](https://www.samsung.com/us/business/support/owners/product/galaxy-s20-fe-5g-us-cellular/), [Redmi Note 13](https://www.mi.com/global/product/redmi-note-13/), [Redmi Note 14 5G](https://www.mi.com/global/product/redmi-note-14-5g/specs/) |
| 1440×3200 | 2.222 | [Galaxy S21 Ultra](https://www.samsung.com/us/business/support/owners/product/galaxy-s21-ultra-5g-us-cellular/) |
| 1220×2712 | 2.223 | [Redmi Note 14 Pro+ 5G](https://www.mi.com/global/product/redmi-note-14-pro-plus-5g/specs/), [motorola edge 60](https://en-us.support.motorola.com/app/answers/detail/a_id/185974/~/specifications---motorola-edge-60) |
| 1084×2412 | 2.225 | [HUAWEI nova 13](https://consumer.huawei.com/levant/phones/nova13/specs/) |
| 1344×2992 | 2.226 | [Pixel 10 Pro XL](https://store.google.com/product/pixel_10_pro_specs?hl=en-US) |
| 720×1604 | 2.228 | [moto g 2025](https://en-ca.support.motorola.com/app/answers/detail/a_id/184288/p/30%2C669%2C80%2C) |
| 1280×2856 | 2.231 | [Pixel 10 Pro](https://store.google.com/product/pixel_10_pro_specs?hl=en-US) |
| 720×1612 | 2.239 | [OPPO A76](https://www.oppo.com/in/smartphones/series-a/a76/specs/) |
| 1080×2424 | 2.244 | [Pixel 9a](https://store.google.com/us/product/pixel_9a_specs?hl=en-US) |
| 720×1640 | 2.278 | [Redmi 14C](https://www.mi.com/ae-en/product/redmi-14-c/specs/) |
| 1080×2520 | 2.333 | [Galaxy Z Flip7](https://www.samsung.com/uk/support/mobile-devices/galaxy-z-flip7-vs-galaxy-z-flip6-comparison/), [Galaxy Z Fold7 외부](https://news.samsung.com/global/samsung-galaxy-z-fold7-raising-the-bar-for-smartphones) |
| 1644×3840 | 2.336 | [Xperia 1 V](https://www.sony.com/electronics/support/mobile-phones-tablets-mobile-phones/xperia-1-v-256gb/specifications) |
| 1080×2640 | 2.444 | [Galaxy Z Flip6](https://www.samsung.com/uk/support/mobile-devices/galaxy-z-flip7-vs-galaxy-z-flip6-comparison/) |
| 968×2376 | 2.455 | [Galaxy Z Fold6 외부](https://news.samsung.com/global/samsung-galaxy-z-fold-6-and-z-flip-6-elevate-galaxy-ai-to-new-heights) |
| 904×2316 | 2.562 | [Galaxy Z Fold5 외부](https://news.samsung.com/ca/announcing-the-new-samsung-galaxy-z-flip5-and-galaxy-z-fold5-delivering-flexibility-and-versatility) |

## 재현과 한계

Windows 프로젝트 루트에서 `.\Tools\build.ps1`을 실행한다. [화면 검사](../Tools/PhoneCheck.cs)는 패널 44개와 웹 화면 8개에 더해 세로가 가로의 1.00~2.80배인 창을 0.01배 간격으로 검사한다. 233개 크기마다 여백 없음, 상하단 소형, 상하단 대형, 비대칭 좌우 여백 포함의 네 가지 조건을 적용해 총 932개 조합을 확인한다.

시작, 코스 선택, 플레이, 일시정지, 실패, 완주 화면에서 노트의 네 모서리, 중앙 양쪽 끝, 결과창 음영, 주요 버튼과 터치 판정, 그리기 용량을 확인한다. [코스 검사](../Tools/Check.cs)는 네 가지 비율에서 180개 코스의 플레이 화면도 표본 검사한다. 6번 코스에서는 진행 중 커버와 내부 화면 크기를 번갈아 적용하고 별 3개로 완주하는지 검사한다.

안전 영역은 여러 상황을 재현하기 위해 지정한 시험값이다. 실제 물리 기기, 운영체제의 호환 모드와 폴더블 힌지, iOS 앱 실행 여부는 이 검사로 보증할 수 없다.
