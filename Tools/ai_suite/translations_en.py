"""Английские тексты: русский оригинал -> перевод. Попадает в таблицу translations (init_db.py).

Ключ — строка ровно как в коде или в контенте БД, {0} {1} — подстановки Loc.F.
Шутки адаптированы, а не переведены дословно. Проверка полноты: python3 Tools/ai_suite/check_translations.py
"""

EN = {
    # ---------- Меню и экраны ----------
    "Симулятор ПВЗ. Клиент всегда прав. К сожалению.": "Pickup point simulator. The customer is always right. Sadly.",
    "Прыгать с 16 кг? Спина проголосовала против.": "Jump with 16 kg? Your back voted against it.",
    "Чувствительность мыши": "Mouse sensitivity",
    "Музыка в меню": "Menu music",
    "Громкость": "Volume",
    "пауза": "paused",
    "Очередь не рассасывается даже на обеде.": "The queue does not take lunch breaks.",
    "Продолжить": "Resume",
    "ночная смена": "night shift",
    "Инвентаризация: не сходится 1 товар. Пересмотри записи с камер и найди подозрительный кадр.":
        "Stocktaking: 1 item is missing. Go through the CCTV and find the suspicious frame.",
    "смена окончена": "shift over",
    "День {0}. Ноги отваливаются, но вы держитесь.": "Day {0}. Your legs are gone, but you're still standing.",
    "📦 Выдано заказов": "📦 Orders handed over",
    "↩ Возвратов обработано": "↩ Returns processed",
    "😡 Злых клиентов": "😡 Angry customers",
    "📱 Спижжено": "📱 Nicked",
    "💸 Штрафы": "💸 Fines",
    "💰 Заработано за день": "💰 Earned today",
    "⭐ Рейтинг": "⭐ Rating",
    "Звание дня: {0}": "Rank of the day: {0}",
    "Домой →": "Go home →",
    "В меню": "Main menu",
    "дома": "home",
    "Вечер. Единственные часы, за которые вас не штрафуют. Чем займёмся?": "Evening. The only hours nobody can fine you for. What's the plan?",
    "вы уволены": "you're fired",
    "Единственная вакансия в городе — VILBERIS. Ваш опыт оценили в 50% денег. Чехлы и апгрейды изъяты.": "The only job left in town is at VILBERIS. Your experience was valued at 50% of your cash. Cases and upgrades confiscated.",
    "Устроиться в Vilberis": "Get a job at Vilberis",
    "поздравляем": "congratulations",
    "Вы купили точку ПВЗ в своём городе. Ирл.": "You bought a pickup point in your own town. IRL.",
    "Теперь у вас: ИП, кассовая дисциплина, договор субаренды, проверки, штрафы за дыхание и настоящая газель по вторникам.":
        "You now own: a sole proprietorship, a sublease, inspections, fines for breathing and a very real van every Tuesday.",
    "Игра пройдена. Или только началась?": "Game complete. Or has it only just begun?",
    "Проснуться": "Wake up",

    # ---------- Телефон ----------
    "Рилсы": "Reels",
    "haha.ru": "haha.ru",
    "«Авось.Авто»": "Maybe Motors",
    "«Девятка», 2004. Не бита, не крашена, не едет.": "2004 Lada. Never crashed, never painted, never starts.",
    "Продам машину. Ключи у бывшей. Машина тоже.": "Car for sale. My ex has the keys. Also the car.",
    "Торг у капота. Капот продаётся отдельно.": "Price negotiable at the hood. Hood sold separately.",
    "Чемодан, собран три года назад. Бутерброд в подарок. Стоп, это моё.": "Suitcase, packed three years ago. Free sandwich inside. Wait, that one is mine.",
    "«Качок-Маркет»": "Gym Bro Market",
    "Протеин со вкусом «как дома». Дома пахло борщом.": "Protein, “tastes like home” flavor. Home tasted like cabbage.",
    "Креатин, 1 кг. Отзыв: «Я стал сильнее, коробки тоже».": "Creatine, 1 kg. Review: “I got stronger. So did the boxes.”",
    "Гейнер «Масса». Пока набирает массу только корзина.": "Mass gainer. So far only the cart is gaining.",
    "Аминокислоты, скидка 70%. На срок годности тоже.": "Amino acids, 70% off. The shelf life is 70% off too.",
    "«Цитаты волка»": "Wolf Quotes",
    "Волк не работает в ПВЗ. Волк там временно.": "The wolf does not work at a pickup point. The wolf is there temporarily.",
    "Упал — отожмись. Уронил коробку — оформи акт.": "If you fall, do push-ups. If the box falls, do paperwork.",
    "Не бойся тяжёлого. Бойся хрупкого.": "Do not fear the heavy. Fear the fragile.",
    "Сильный не тот, кто поднял, а тот, кто нашёл ячейку.": "Strong is not he who lifts, but he who finds the right cell.",
    "«Дайбокальчик»": "Swipe & Sip",
    "Кирилл, 31. «Ищу тишину». Живёт с перфоратором.": "Kyle, 31. “Looking for silence.” Lives with a jackhammer.",
    "Артём, 28. На всех фото рыба. На последнем она моргает.": "Artie, 28. A fish in every photo. In the last one it blinks.",
    "Новый лайк! Это клиент с возвратом. «Вы меня помните?»": "New like! It is the guy with the return. “Remember me?”",
    "Он: «Как дела?» Ты: «Ваше обращение зарегистрировано».": "Him: “How are you?” You: “Your request has been registered.”",
    "«Безделушкино»": "Trinket Town",
    "Подставка под подставку, 99 ₽. В корзине уже три.": "A coaster for your coaster, 99 ₽. Three already in the cart.",
    "Лампа-гусь. Светит с осуждением. Беру.": "Goose lamp. Shines with judgment. Sold.",
    "Вы искали: тишина. Нет в наличии.": "You searched for: silence. Out of stock.",
    "Свеча «Уволилась». Пахнет кофе и свободой.": "“I Quit” candle. Smells of coffee and freedom.",
    "Сторис": "Stories",
    "Вчерашнее селфи. Фильтр «я выспалась». Никто не поверил.": "Yesterday's selfie. “Well rested” filter. Nobody bought it.",
    "Видео из кальянной: 12 секунд дыма, 3 секунды смысла.": "Hookah bar video: 12 seconds of smoke, 3 seconds of meaning.",
    "Опрос «Выложить?» 100% за. Голосовала ты.": "Poll: “Should I post it?” 100% yes. You were the only vote.",
    "Бывший посмотрел первым. И опять поставил двойку.": "Your ex watched it first. Gave it a two, again.",
    "Сообщения": "Messages",
    "Банк: «Данил, мы не злимся. Мы начисляем».": "Bank: “Danny, we are not angry. We are adding interest.”",
    "«Займ одобрен! Тот, который вы не просили».": "“Loan approved! The one you did not ask for.”",
    "Коллектор Игорь: «Добрый день». Через час: «Уже не добрый».": "Igor, collections: “Good afternoon.” An hour later: “Not anymore.”",
    "Мама: «Ты поел?» Единственное сообщение без процентов.": "Mom: “Did you eat?” The only message with no interest rate.",
    "«Крути-Плати»": "Spin & Weep",
    "Бесплатное вращение! Выигрыш: ещё одно вращение.": "Free spin! You won: another spin.",
    "Почти джекпот: лимон, лимон, акт о возврате.": "Almost a jackpot: lemon, lemon, return form.",
    "Вы выиграли 500 ₽! Чтобы вывести, внесите 600.": "You won 500 ₽! To withdraw it, deposit 600.",
    "Нам вы верны дольше, чем кому-либо. Держите бонус.": "Your longest relationship is with us. Here is a bonus.",
    "«ЛудоТВ»": "Bad Bet TV",
    "Стример выиграл миллион. Миллион нарисован. Стример тоже.": "The streamer won a million. The million is fake. So is the streamer.",
    "Стопроцентная схема: ставишь всё. На этом схема кончается.": "A 100% system: bet everything. That is the whole system.",
    "«Ребята, это последняя ставка». Серия 48.": "“Guys, this is the last bet.” Episode 48.",
    "Комментарий: «У меня сработало!» Аккаунту один час.": "Comment: “It worked for me!” The account is one hour old.",
    "«Вайбик»: бабушка": "Grandma's chat",
    "«С добрым утром!» Роза, котёнок, блёстки. 5:02.": "“Good morning!” A rose, a kitten, glitter. 5:02 AM.",
    "«Перешли десятерым, или картошка не взойдёт».": "“Forward this to ten people or the potatoes will not grow.”",
    "Голосовое, 4 минуты. В конце: «Ой, оно пишет?»": "Voice message, 4 minutes. At the end: “Oh, is it recording?”",
    "«Дом стоит, крыша держится. Держись и ты».": "“The house stands, the roof holds. You hold on too.”",
    "«Одноклеточники»": "Old Classmates",
    "Вас отметили на фото 2009 года. Отрицать поздно, там лицо.": "You were tagged in a 2009 photo. No use denying it, there is a face.",
    "Бывший директор дарит вам подарок: «Сыр». Какая наглость.": "Your old director sent you a gift: “Cheese”. The nerve.",
    "Вова из 9 «Б» теперь коуч. В школе учил списывать.": "Vince from school is a life coach now. He used to teach cheating.",
    "Кто-то поставил «Класс!» Кто, не установлено: камера не работала.": "Someone liked your photo. Suspect unknown: the camera was off.",
    "«Поздравлялка»": "Greeting Blaster",
    "С Яблочным Спасом! Отправлено всем 214 контактам. И автосервису.": "Happy Apple Day! Sent to all 214 contacts. And the car service.",
    "С Днём ПВЗ! Такого праздника нет. Поздравлены все.": "Happy Pickup Point Day! No such holiday. Everyone was congratulated.",
    "Открытка «Счастья в дом!» Дом пока выкупаем.": "Card: “Joy to your home!” The home is still being bought back.",
    "Ответ: «Спасибо, а кто это?» Это начальник.": "Reply: “Thanks, who is this?” It is the boss.",
    "Дальше [F]": "Next [F]",
    "Личное. За перегородкой никто не осудит.": "Private. Nobody judges you behind this door.",
    "К сожалению, мы не готовы пригласить вас на следующий этап. На этот тоже.": "Unfortunately, we cannot invite you to the next stage. Or to this one.",
    "Отклик просмотрен. На этом хорошие новости закончились.": "Application viewed. That was the end of the good news.",
    "Резюме поднято в поиске. Теперь вас не берут чаще.": "Your resume was boosted. Now more people turn you down.",
    "Вакансии рядом с вами. Работы рядом нет": "Jobs near you. No work near you",
    "Ваше резюме видят все. Всем всё равно.": "Everyone can see your resume. Nobody cares.",
    "Отклик просмотрен: отказ": "Application viewed: rejected",
    "Откликов: {0}   Приглашений: 0": "Applied: {0}   Invited: 0",
    "Откликнуться": "Apply",
    "Грузчик-аналитик": "Loader-Analyst",
    "ООО «Рога и логистика»": "Hooves & Logistics Ltd.",
    "от 0 до 200 000 ₽": "from 0 to 200,000 ₽",
    "Вы подняли 40 кг, но не подняли вопрос.": "You lifted 40 kg but never raised a question.",
    "Менеджер без опыта": "Entry-Level Manager",
    "Опыт работы от 6 лет": "6+ years required",
    "45 000 ₽": "45,000 ₽",
    "Опыта у вас нет. А нам нужно, чтобы его не было уже шесть лет.": "You have no experience. We need someone who has had none for six years.",
    "Джун-разработчик": "Junior Developer",
    "Стартап в подвале": "A startup in a basement",
    "печеньки": "paid in cookies",
    "Ищем джуна с опытом синьора и запросами стажёра.": "We want a junior with a senior's experience and an intern's demands.",
    "Тайный покупатель": "Mystery Shopper",
    "Сеть «Пятачок»": "Piglet Stores",
    "30 000 ₽": "30,000 ₽",
    "Вас раскрыли: вы откликнулись под своим именем.": "Your cover is blown: you applied under your real name.",
    "Водитель погрузчика": "Forklift Driver",
    "Склад, три часа пешком": "Warehouse, a three-hour walk",
    "60 000 ₽ на руки": "60,000 ₽ take-home",
    "Погрузчик выбрал другого кандидата.": "The forklift chose another candidate.",
    "Оператор колл-центра": "Call Center Agent",
    "Банк «Надёжный, честно»": "Reliable Bank, Honestly",
    "оклад + крики": "salary + yelling",
    "Ваш отклик очень важен для нас. Оставайтесь на линии.": "Your application is very important to us. Please stay on the line.",
    "Директор по счастью": "Chief Happiness Officer",
    "Офис без окон": "An office with no windows",
    "платим счастьем": "paid in happiness",
    "Мы искали кого-то счастливее. Не нашли, но и вас не возьмём.": "We wanted someone happier. Found nobody, and still not you.",
    "Сотрудник ПВЗ": "Pickup Point Clerk",
    "ПВЗ через дорогу": "Pickup point across the road",
    "на 500 ₽ больше": "500 ₽ more",
    "Позвонили вашему начальнику. Говорит, вы сейчас в телефоне.": "We called your boss. Apparently you are on your phone right now.",
    "Курьер мечты": "Dream Courier",
    "Доставка «Ещё вчера»": "Yesterday Delivery",
    "за каждый целый заказ": "per box that survives",
    "Курьер с вашим отказом уже выехал.": "The courier with your rejection is already on the way.",
    "Блогер на окладе": "Salaried Influencer",
    "Агентство «Охваты»": "Big Reach Agency",
    "бартер: носки": "barter: socks",
    "Ваш охват — три человека, и один из них мама.": "Your reach is three people, and one of them is your mom.",
    "Охранник склада": "Warehouse Guard",
    "ЧОП «Сон»": "Deep Sleep Security",
    "сутки через сутки": "24 on, 24 off",
    "Проспали ваш отклик. Вы бы вписались.": "We slept through your application. You would have fit right in.",
    "Спец на все руки": "Generalist",
    "Фирма «Сами не знаем»": "We're Not Sure Either Inc.",
    "договорная": "negotiable",
    "Договориться не удалось. Мы даже не начинали.": "Negotiations failed. We never started them.",
    "Выбрали другого кандидата. Его не существует, но он сильнее.": "We went with another candidate. He does not exist, but he is stronger.",
    "Ваше резюме прочитал робот. Роботу не понравилось.": "A robot read your resume. The robot did not like it.",
    "Мы вам перезвоним. Это не обещание, это жанр.": "We will call you back. Not a promise, just a genre.",
    "Вакансия закрыта в 2019 году. Висит для красоты.": "This job closed in 2019. We keep it up for decoration.",
    "Спасибо за интерес к нашей компании! Он не взаимный.": "Thank you for your interest in our company! It is not mutual.",
    "Отказ отправлен раньше отклика. Работаем на опережение.": "The rejection went out before you applied. We are proactive.",
    "Для отказа нужен опыт отказов от трёх лет. Копите.": "A rejection requires three years of rejections. Keep going.",
    "Дружный коллектив проголосовал. Дружно против.": "Our friendly team took a vote. A friendly no.",
    "Вы не сдали тестовое на 40 часов. Мы его ещё не присылали.": "You failed the 40-hour test task. We have not sent it yet.",
    "Место занял племянник директора. Он тоже не рад.": "The director's nephew got it. He is not happy either.",
    "Работодатель открыл ваше резюме и закрыл глаза.": "The employer opened your resume and closed his eyes.",
    "Мы сохраним ваше резюме в базе. База у нас под столом.": "We will keep your resume on file. The file is under the desk.",
    "Вы слишком хороши, чтобы столько не получать.": "You are too qualified to be paid this little.",
    "Ищем стрессоустойчивых. Вы открыли это письмо и вздохнули.": "We need people who handle stress. You opened this and sighed.",
    "Хавчик": "Snacks",
    "Донат": "Shop",
    "Свайп [F]": "Swipe [F]",
    "Употребить — {0} ₽": "Consume — {0} ₽",
    "Куплено": "Owned",
    "📱 Продать чехол +150 ₽ ({0} шт.)": "📱 Sell a phone case +150 ₽ ({0} left)",
    "🏪 Точка ПВЗ ирл — 400 000 ₽": "🏪 Pickup point IRL — 400,000 ₽",

    "Сканер": "Scanner",
    "Ремонт": "Repairs",
    "Сейчас работаем здесь": "Where you work now",
    "Следующий ремонт": "Next renovation",
    "Откроется утром": "Opens in the morning",
    "Бригада уже едет": "The crew is on its way",
    "Нанять бригаду — {0} ₽": "Hire the crew — {0} ₽",
    "Ячеек: {0}, окон: {1}, выплаты +{2}%": "Slots: {0}, windows: {1}, pay +{2}%",
    "Дальше расти некуда: там соседи. Пока живые.": "Nowhere left to grow: neighbours behind that wall. Still alive.",
    "🔨 Бригада приедет ночью. Просили убрать ценное и не спрашивать.": "🔨 The crew comes tonight. They asked you to hide valuables and not to ask questions.",
    "📱 GAZON: «Поздравляем с ростом! Аренда выросла вместе с вами»": "📱 GAZON: “Congratulations on your growth! Your rent grew with you”",
    "Как есть": "As is",
    "Салон съехал, стены остались. Контур на полу тоже.": "The funeral parlour moved out, the walls stayed. So did the outline on the floor.",
    "Косметический ремонт": "Fresh coat of paint",
    "Краска и большой коврик. Грязнулька оставляет две лужи вместо четырёх.": "Paint and a big doormat. Baddies leave two puddles instead of four.",
    "🔨 Стены покрасили, контур на полу закрасили. Чей он был, не уточняли.": "🔨 Walls painted, outline on the floor painted over. Nobody asked whose it was.",
    "Стеллаж Г": "Rack D",
    "Ещё 8 ячеек. Собран по инструкции от гроба, поэтому держит лучше прежних.": "8 more slots. Built from coffin instructions, so it's sturdier than the others.",
    "🔨 Собрали стеллаж Г. Лишними остались шесть ручек.": "🔨 Rack D is up. Six handles left over.",
    "Третье окно": "Third window",
    "Окно всегда было, с занавеской. За ним кто-то сидел. Уволился.": "The window was always there, behind a curtain. Someone sat in it. They quit.",
    "🔨 Открыли третье окно. Чай за ним ещё тёплый.": "🔨 The third window is open. The tea behind it is still warm.",
    "Склад за стеной": "Storage behind the wall",
    "Ещё 16 ячеек в бывшем холодильном зале. Прохладно круглый год.": "16 more slots in the former cold room. Chilly all year round.",
    "🔨 Снесли стену, за ней склад. На крючке остался номерок. Один.": "🔨 Wall down, storage found. One numbered tag still on the hook.",
    "Второй зал": "Second hall",
    "Скамейки и кофе. Клиенты у окон злятся медленнее: они уже насиделись.": "Benches and coffee. Customers at the windows lose patience slower: they're well rested.",
    "🔨 Открыли второй зал. Клиенты сидят рядами и молчат. По привычке.": "🔨 Second hall open. Customers sit in rows in silence. Force of habit.",
    "Сейчас в руке": "In your hand",
    "Следующий": "Next one",
    "Возврат: {0:0.0} сек": "Return: {0:0.0} s",
    "Купить — {0} ₽": "Buy — {0} ₽",
    "Лучше уже некуда. Дальше только статья.": "It doesn't get better than this. The next level is prison.",
    "MONDEO RGB3000": "MONDEO RGB3000",
    "Подсветка, вентилятор, луч на 6 метров [ЛКМ]. Сканирует всё. Людей тоже.": "RGB, a fan and a 6-metre beam [LMB]. Scans everything. People too.",
    "MONDEO переливается. Смысла нет, но красиво.": "The MONDEO shimmers. Pointless, but pretty.",
    "MONDEO: заряд {0}с": "MONDEO charging {0}s",
    "MONDEO на проверке": "MONDEO under inspection",
    "[ЛКМ] Принять товар": "[LMB] Scan the goods",
    "[ЛКМ] ОСТОРОЖНО: примешь человека": "[LMB] CAREFUL: you'll scan a person",
    "Все ячейки заняты. Лучу некуда складывать.": "All cells are taken. The beam has nowhere to put it.",
    "16 кг луч не тянет. Руками.": "16 kg is too much for the beam. Use your hands.",
    "МУЖЧИНА": "MALE", "ЖЕНЩИНА": "FEMALE", "ГРЯЗНУЛЬКА": "BADDIE", "КУРЬЕР": "COURIER",
    "📦 Товар принят: {0}, {1} г., б/у, без упаковки. Ячейка {2}": "📦 Item received: {0}, age {1}, used, no packaging. Cell {2}",
    "📦 Товар принят: {0}, {1} г., б/у. Ячеек нет, отправлен в сортировочный центр": "📦 Item received: {0}, age {1}, used. No free cells, forwarded to the sorting centre",
    "Приёмка клиента без накладной": "Customer received without a waybill",
    "Оптовая приёмка людей требует лицензии": "Receiving people in bulk requires a licence",
    "🧓 MONDEO: «Товар снят с производства в 1941 году». Бабушка погрозила сканеру пальцем.": "🧓 MONDEO: “Item discontinued in 1941.” Granny wagged a finger at the scanner.",
    "Он сопротивляется. И матом.": "He resists. Loudly.",
    "Взять посетителя ({0})": "Take the visitor ({0})",
    "🎁 Посетитель выдан родным. Благодарность +{0} ₽": "🎁 Visitor returned to the family. Gratitude +{0} ₽",

    # ---------- Грязнульки ----------
    "Мне одну коробочку. И розетку": "One little box. And a socket",
    "Семь вечера — это утро, но с характером": "Seven p.m. is morning with attitude",
    "Лужа не моя. Она со мной пришла": "Not my puddle. It just came with me",
    "Паспорт? Сразу два. Второй чей-то": "ID? Here's two. One's somebody's",
    "Я с такими вообще не связываюсь": "I never go for girls like that",
    "Мне нужна серьёзная, домашняя": "I need a serious, homely girl",
    "Фу, клёш. Кто это вообще носит?": "Ew, flares. Who even wears those?",
    "Девушка, вам донести?": "Miss, can I carry that?",
    "А она в какую сторону пошла?": "Which way did she go?",
    "Девушка, я тоже без шапки!": "Miss, I'm not wearing a hat either!",
    "Тут наших сдали? В тапках были": "Did we lose someone here? In slippers",
    "Мне СМС: родственник ждёт в ячейке": "Got a text: a relative is in a cell",
    "Дышит! А можно оформить возврат?": "Still breathing! Can I return them?",
    "В целости. Спасибо, что не кантовали": "In one piece. Thanks for the care",
    "🧻 Пол снова похож на пол. +{0} ₽": "🧻 The floor looks like a floor again. +{0} ₽",
    "Грязь в зале. Клиентка оценена на 5,0, пол на 1,2": "Dirt in the hall. The customer is rated 5.0, the floor 1.2",
    "👖 Обнаружена грязнулька. Вызван клининг. Клининг попросил её номер.": "👖 Baddie detected. Cleaning crew called. The crew asked for her number.",
    "⚡ Грязнулька оставила энергетик за скорость.": "⚡ The baddie left you an energy drink for being quick.",
    "💔 Она ушла. Парни вспомнили, что злятся.": "💔 She's gone. The guys remembered they were angry.",
    "🎁 Новый сканер: {0}": "🎁 New scanner: {0}",
    "📦 МЕРТВЕХ заметил вмятину раньше вас. Штрафа нет.": "📦 The scanner spotted the dent before you did. No fine.",

    # ---------- Персонажи ----------
    "кто сегодня на смене?": "who's on shift today?",
    "Уволить можно любого. Начни с того, кого не жалко.": "Anyone can be fired. Start with whoever you'd miss least.",
    "[{0}] Выбрать": "[{0}] Choose",
    "← Назад": "← Back",
    "🏋 Лёха, 23": "🏋 Lyokha, 23",
    "Грузчик по жизни": "Loader by destiny",
    "Копит на переезд к другу в Питер. Чемодан собран три года назад, бутерброд в нём уже можно прописать отдельно.":
        "Saving up to move in with a mate in Petersburg. His suitcase has been packed for three years. The sandwich inside now qualifies as a tenant.",
    "Тяжёлую коробку поднимает за 6 нажатий вместо 10 и не замедляется с ней": "Lifts heavy boxes in 6 presses instead of 10 and isn't slowed by them",
    "Приёмка просрочивается позже": "Boxes at receiving go overdue later",
    "Улыбка держится меньше: лицо не привыкло": "His smile lasts less: the face isn't used to it",
    "«Я тут временно». Третий год": "“I'm only here temporarily.” Year three",
    "Билет в Питер": "A ticket to Petersburg",
    "Московский вокзал, дождь. Димон обнимает и ведёт показать, где работает. Вывеска: «gazon». «Я ж говорил, в логистике. Завтра твоя первая смена». На бейдже написано «Саша».":
        "Petersburg station, rain. Dimon hugs you and takes you to see where he works. The sign says “gazon”. “Told you, logistics. Your first shift is tomorrow.” The name tag says “Sasha”.",
    "😁 Диана, 22": "😁 Diana, 22",
    "Голос поддержки": "Voice of Support",
    "Работала в колл-центре. Клиент умер на линии, и ей снизили премию: разговор завершил он, а не она.":
        "Ex call centre. A customer died on the line and her bonus was cut: he ended the call, not her.",
    "Пока стоит у стойки, терпение у окон тает на четверть медленнее": "While she's at the counter, patience at the windows drains a quarter slower",
    "Улыбка держится 15 секунд вместо 10": "Her smile lasts 15 seconds instead of 10",
    "Тяжёлую коробку поднимает за 14 нажатий": "Needs 14 presses to lift a heavy box",
    "«Я вас услышала». Не услышала": "“I hear you.” She doesn't",
    "Салон, где молчат": "A salon where nobody talks",
    "Диана открыла молчаливый маникюр. Клиентки плачут молча. Рейтинг 5,0. Бывший наконец исправил двойку на тройку.":
        "Diana opened a silent nail salon. Clients cry quietly. Rating: 5.0. Her ex finally changed his two stars to three.",
    "💸 Данил, 25": "💸 Danil, 25",
    "20 микрозаймов, 21 депозит": "20 payday loans, 21 deposits",
    "Первый займ взял на курс «Войти в IT». Остальные — чтобы отыграться. Система рабочая, просто казино её пока не поняло.":
        "Took the first loan for a “Get into IT” course. The rest were to win it back. The system works, the casino just hasn't understood it yet.",
    "Незаметно вскрывает упаковку (клавиша X): чехол у него, а коробка остаётся на полке. Попадается вдвое реже":
        "Quietly opens parcels (X key): he gets the case, the box stays on the shelf. Gets caught half as often",
    "В «Глазе Бога» два варианта вместо трёх": "Two options instead of three in the “Eye of God”",
    "5% заработка за смену уходит на депозит": "5% of each shift's earnings goes into a deposit",
    "«День в карете, два пешком»": "“One day in a carriage, two on foot”",
    "Закрыть все займы": "Pay off every loan",
    "Данил выиграл. Закрыл все 20 займов, вышел на улицу, вдохнул полной грудью и внёс 23-й депозит. День в карете.":
        "Danil won. He paid off all 20 loans, stepped outside, took a deep breath and made deposit number 23. One day in a carriage.",
    "📹 Марина, 27": "📹 Marina, 27",
    "Бывшая охрана": "Ex-security",
    "Пять лет ловила воришек в гипермаркете. Выносил директор: начал с сыра, закончил крышей. Крышу она ему придержала.":
        "Spent five years catching shoplifters at a hypermarket. It was the director: he started with cheese and finished with the roof. She held the roof for him.",
    "Ночью две лишние камеры зачёркнуты, а за находку платят вдвое больше": "At night two wrong cameras are crossed out and the find pays double",
    "Курьер уступает в 75% случаев вместо 55%": "The courier backs down 75% of the time instead of 55%",
    "Ошибки с клиентами обходятся в полтора раза дороже": "Mistakes with customers cost half as much again",
    "«Пакет откройте». Вместо «здравствуйте»": "“Open the bag.” Instead of “hello”",
    "Выкупить бабушкин дом": "Buy back grandma's house",
    "Марина спасла бабушкин дом. В нём открыли пункт выдачи. Бабушка сидит на приёмке и штрафует. Рация теперь отвечает каждый день. Приём.":
        "Marina saved grandma's house. They opened a pickup point in it. Grandma works receiving and hands out fines. The radio now answers every day. Over.",
    "📱 Вскрыто и заклеено. Скотч ровнее заводского.": "📱 Opened and resealed. The tape is straighter than the factory's.",
    "Тут уже вскрывали. Вы же и вскрывали.": "This one's been opened already. By you.",
    "📦 Клиент открыл коробку, а там пусто. Возврат. «Шо, уже не подарок?»": "📦 The customer opened the box and it was empty. Return. “What, not a present any more?”",
    "💸 Данил внёс депозит: −{0} ₽. День в карете.": "💸 Danil made a deposit: −{0} ₽. One day in a carriage.",

    # ---------- Мечта ----------
    "💰 {0}: {1} из {2} ₽": "💰 {0}: {1} of {2} ₽",
    "🎁 {0} — {1} ₽": "🎁 {0} — {1} ₽",
    "мечта сбылась": "dream achieved",
    "На счёте осталось {0} ₽. Приложение уже придумывает, за что их списать.": "{0} ₽ left in the account. The app is already thinking of a reason to take it.",
    "🎁 Мама нашла в куртке {0} ₽ и доложила в чемодан. Записка: «4 звезды».": "🎁 Mum found {0} ₽ in a jacket and slipped it into your suitcase. The note says: “4 stars”.",

    # ---------- Сканеры ----------
    "ШИФЕРЛАБ С-1": "SHIFTLAB S-1",
    "Достался от Саши. Замотан скотчем. Иногда пикает ночью, сам.": "Inherited from Sasha. Held together with tape. Sometimes beeps at night, on its own.",
    "ДАТАЛОХ 200": "DATALOL 200",
    "Чуть быстрее. После скана говорит «лох». Непонятно кому.": "Slightly faster. Says “lol” after each scan. Nobody knows at whom.",
    "ДАТАЛОХ: «Лох».": "DATALOL: “Lol.”",
    "BEBRA ПГ-22": "BEBRA PG-22",
    "Пахнет. Очередь держит дистанцию и злится чуть медленнее.": "It smells. The queue keeps its distance and gets angry a little slower.",
    "BEBRA пикнула. Запахло.": "The BEBRA beeped. Something smells.",
    "МЕРТВЕХ 610": "DEADTECH 610",
    "Видит помятое заранее: первая помятая за смену без штрафа. Запах от BEBRA остался.": "Spots dents in advance: the first dented box each shift is free. The BEBRA smell stayed.",
    "МЕРТВЕХ: «Списано».": "DEADTECH: “Written off.”",
    "ХАНА-ВЕЛЛ 1900": "HONEYWELP 1900",
    "Военная серия. Выдержал падение с 5 этажа. Прошлый владелец проверял вместе с ним.": "Military grade. Survived a fall from the 5th floor. The previous owner tested it personally.",
    "ХАНА-ВЕЛЛ доложил о потерях.": "HONEYWELP has reported the losses.",

    # ---------- Мини-игры ----------
    "«Ну это… {0}»": "“Well, it's… {0}”",
    "🧓 Крокодил с бабушкой": "🧓 Charades with granny",
    "👁 «Глаз Бога» (пиратская версия)": "👁 “Eye of God” (cracked version)",
    "Клиент без кода. Посмотри, какая на нём кофта, и найди профиль:": "No pickup code. Check the colour of their top and find the profile:",
    "+7 9** ***-**-** · человек в {0} кофте": "+7 9** ***-**-** · person in a {0} top",
    "красной": "red", "синей": "blue", "зелёной": "green", "жёлтой": "yellow", "розовой": "pink", "фиолетовой": "purple",
    "«Не-е-ет, не то…» (осталась 1 попытка)": "“Nooo, not that…” (1 try left)",
    "ДОЛБИ ПРОБЕЛ!": "MASH SPACE!",
    "Идёт важный процесс": "Important business",
    "Перекур. ПВЗ «закрыт»": "Smoke break. We're “closed”",

    # ---------- HUD ----------
    "День {0}": "Day {0}",
    "зв.": "stars",
    "Дофамин {0}с — улыбка [R]": "Dopamine {0}s — smile [R]",
    "Улыбаешься {0}с": "Smiling {0}s",
    "Энергетик {0}с": "Energy drink {0}s",
    "Чача с сырком {0}с": "Moonshine combo {0}s",
    "Одноразка {0}с": "Dill vape {0}s",
    "Крокодил: жми [1–3]": "Charades: press [1–3]",
    "«Глаз Бога»: жми [1–3]": "“Eye of God”: press [1–3]",
    "Жми показанную клавишу!": "Hit the key on screen!",
    "Тяжёлая! Долби пробел": "Heavy! Mash space",
    "Туалет. Телефон — [Q]": "Toilet. Phone — [Q]",
    "Перекур. Очередь копит ненависть.": "Smoke break. The queue is brewing hatred.",
    "Возврат → оранжевый стол": "Return → the orange table",
    "Коробка → ячейка {0}": "Box → cell {0}",
    "Выдай заказ в розовом окне": "Hand it over at a pink window",
    "Срочно в туалет! Дверь у приёмки": "Toilet, now! The door by receiving",
    "До конца смены разложи с приёмки: {0}": "Shelve from receiving before closing: {0}",
    "Бабушка у окна ждёт крокодила": "Granny at the window wants charades",
    "Ждут: {0}": "Waiting: {0}",
    "Разложи коробки с приёмки: {0}": "Shelve the boxes from receiving: {0}",
    "Передышка. Ненадолго.": "A breather. A short one.",

    # ---------- Подсказки ----------
    "Взять коробку (тяжёлая!)": "Lift the box (heavy!)",
    "Взять коробку (хрупкое!)": "Take the box (fragile!)",
    "Взять коробку": "Take the box",
    "Взять заказ ({0})": "Take the order ({0})",
    "Взять возврат": "Take the return",
    "Вызвать курьера на стрелку": "Square up to the courier",
    "Обработать возврат (держи E)": "Process the return (hold E)",
    "Положить в ячейку {0}": "Put into cell {0}",
    "Перекур недоступен ({0}с)": "No smoke break yet ({0}s)",
    "Закрыть ПВЗ и выйти на перекур": "Close up and go for a smoke",
    "С коробкой в туалет нельзя": "No boxes in the toilet",
    "Закрыть ПВЗ и сесть подумать": "Close up and sit down to think",
    "Пока не хочется": "Don't need to go yet",
    "Играть в «крокодила» с бабушкой": "Play charades with granny",
    "Пробить в «Глазе Бога»": "Look them up in “Eye of God”",
    "Выдать заказ": "Hand over the order",
    "Ячейка {0}": "Cell {0}",
    "Уже несут!": "It's coming!",

    # ---------- Тосты ----------
    "💳 Куплено: {0}": "💳 Bought: {0}",
    "{0}. Пошло!": "{0}. Down the hatch!",
    "📱 Чехол ушёл за 150 ₽. Улицы помнят.": "📱 The case went for 150 ₽. The streets remember.",
    "🚌 Приехал на автобусе. +20 секунд к смене.": "🚌 Took the bus. +20 seconds to the shift.",
    "🎤 Ваш фристайл попал в сторис. +20 ₽": "🎤 Your freestyle made someone's story. +20 ₽",
    "🧓 Угадал! Бабушка довольна.": "🧓 Correct! Granny is pleased.",
    "🧓 Бабушка ушла вспоминать. −0.1 ★": "🧓 Granny went home to remember. −0.1 ★",
    "👁 Пробит. Код восстановлен. Как в старые добрые.": "👁 Found. Code restored. Just like the good old days.",
    "Не тот профиль. Очередь агрится.": "Wrong profile. The queue is getting feisty.",
    "Клиент уже ушёл. Коробка осталась.": "The customer has left. The box has not.",
    "🎯 Идеальная выдача!": "🎯 Perfect handover!",
    "🏋 Не поднял. Спина передаёт привет.": "🏋 Couldn't lift it. Your back sends its regards.",
    "📹 Товар найден в шкафчике Санька. Санёк говорит «это не то, чем кажется». +{0} ₽":
        "📹 Found it in Sanyok's locker. Sanyok says “it's not what it looks like”. +{0} ₽",
    "👗 Она пошла ВСЁ перемерять. Улыбайся [R], пока не поздно!": "👗 She's going to try on EVERYTHING. Smile [R] while you still can!",
    "😁 Вскрыла {0} коробок. Но вы улыбались — рейтинг спасён!": "😁 She opened {0} boxes. But you smiled, so the rating survives!",
    "📦×{0} Вскрыла всё, вернула всё. Вы не улыбались. −0.3 ★": "📦×{0} Opened it all, returned it all. You weren't smiling. −0.3 ★",
    "📦 Возврат на стойке. Кто-то «просто глянул».": "📦 A return on the counter. Somebody was “just looking”.",
    "🗣 Вы ответили. [цензура]. Клиент проникся уважением. +0.05 ★": "🗣 You answered back. [censored]. The customer respects that. +0.05 ★",
    "😡 Клиент ушёл злой. Рейтинг падает.": "😡 The customer stormed out. The rating drops.",
    "Это спиздить не получится. Пока.": "Can't nick that. Yet.",
    "Служба безопасности видела, как вы «переставляли» коробку себе в рюкзак.": "Security watched you “relocate” a box into your backpack.",
    "🤫 Внутри был чехол на Poco X7 Pro Max 48px. Классика.": "🤫 Inside: a case for a Poco X7 Pro Max 48px. A classic.",
    "😴 Нечем улыбаться. Полистай рилсы [Q]": "😴 Nothing left to smile with. Scroll some reels [Q]",
    "💊 Дофамин! Улыбка доступна по [R] ({0}с)": "💊 Dopamine! Smile unlocked on [R] ({0}s)",
    "📦 Клиент ушёл без заказа. Верни в ячейку {0}": "📦 The customer left without the order. Put it back into {0}",
    "Стеллажи забиты! Освободи ячейки.": "The shelves are full! Free up some cells.",
    "🤝 «Извини, брат, спешил». Компенсация +100 ₽": "🤝 “Sorry, bro, I was in a rush.” Compensation +100 ₽",
    "🚚 Курьер уехал. Стрелка отменяется.": "🚚 The courier drove off. No showdown today.",
    "🚚 Склад забит. Водитель посмотрел, вздохнул и уехал с коробками.": "🚚 No room left. The driver looked, sighed and took the boxes away.",
    "📦🔥 Кажется, «хрупкое» летело особенно красиво. Курьер с вопросом.": "📦🔥 The “fragile” one flew beautifully. The courier wants a word.",
    "🚚 Поздняя поставка, {0} шт.! Разложи всю приёмку до конца смены, иначе −{1:0} ₽ за коробку.":
        "🚚 Late delivery, {0} boxes! Clear all of receiving before closing or it's −{1:0} ₽ a box.",
    "↩️ Возврат обработан. +{0} ₽": "↩️ Return processed. +{0} ₽",
    "🚬 ПВЗ «закрыт». Очередь в ярости копится.": "🚬 We're “closed”. The queue grows, furiously.",
    "⚡ Энергетик + ашкудэ зашли идеально. Скорость и дофамин!": "⚡ Energy drink + vape hit just right. Speed and dopamine!",
    "🚽 ПВЗ «закрыт по техническим причинам». Телефон сам оказался в руке.": "🚽 “Closed for technical reasons”. The phone just appeared in your hand.",
    "🚽 Организм намекает. Туалет — рядом со служебным выходом.": "🚽 Nature is hinting. The toilet is next to the staff exit.",
    "⚡ За бачком нашёлся энергетик и ашкудэ. Скорость и дофамин!": "⚡ Found an energy drink and a vape behind the cistern. Speed and dopamine!",
    "🧻 Полегчало. Никто не заметил. Вроде.": "🧻 Relief. Nobody noticed. Probably.",
    "✅ Выдано! +{0} ₽": "✅ Handed over! +{0} ₽",

    # ---------- Штрафы ----------
    "Приёмка не разложена: {0} шт.": "Receiving not cleared: {0} boxes",
    "Приёмка не разложена: {0} шт. Вычли за {1}, остальные вам простили": "Receiving not cleared: {0} boxes. Charged for {1}, the rest are forgiven",
    "Приёмка не разложена": "Receiving not cleared",
    "Просрочена приёмка": "Receiving overdue",
    "Клиент пожаловался, что вы дышали": "A customer complained that you were breathing",
    "Помятая коробка на фотоотчёте": "Dented box in the photo report",
    "Слишком долго смотрели в окно": "Looked out of the window for too long",
    "Улыбка не соответствует брендбуку": "Smile does not comply with the brand book",
    "Скотч отклеен под неправильным углом": "Tape peeled off at the wrong angle",
    "Найден перекур на камере №4": "Smoke break spotted on camera 4",
    "Моргали чаще, чем предусмотрено регламентом": "Blinked more often than regulations allow",
    "Клиент ушёл довольным, но без отзыва": "Customer left happy but without a review",
    "Коробка стояла логотипом к стене. Логотипу обидно": "Box was facing the wall. The logo is hurt",
    "Пользовались кулером в рабочее время": "Used the water cooler during working hours",
    "Тень сотрудника не в фирменных цветах": "Employee's shadow is not in brand colours",
    "Помятая коробка (спасибо курьеру)": "Dented box (thank the courier)",
    "Помятая коробка при выдаче": "Box dented at handover",
    "У курьера кенты в Яндекс.Доставке. Стрелка не задалась": "The courier has mates in delivery. The showdown went badly",
    "Спалили на перекуре. Жалоба в поддержку": "Caught smoking. Complaint filed",
    "Залипание в телефон при клиентах": "Glued to the phone in front of customers",
    "Недостача не найдена. Вычли из ЗП": "Missing item not found. Docked from your pay",
    "Жалоба на лексику сотрудника": "Complaint about employee's vocabulary",
    "Не дотерпел. Химчистка формы за ваш счёт": "Didn't make it. Dry cleaning is on you",
    "Спалили: ПВЗ закрыт, сотрудник «на складе». Жалоба": "Busted: closed, employee “in the stockroom”. Complaint",

    # ---------- Реплики ----------
    "Мне бы заказик забрать": "I'm here for my little parcel",
    "Код: 4-8-15-16-23-42": "Code: 4-8-15-16-23-42",
    "Я быстро, такси ждёт": "Quickly please, my taxi's waiting",
    "Тут моя посылочка!": "My parcel is here!",
    "Только не говорите, что потеряли": "Just don't tell me you lost it",
    "У меня код не пришёл!!": "I never got a code!!",
    "Телефон сел, выдайте так": "Phone's dead, just give it to me",
    "Какой ещё код?!": "What code?!",
    "Я буду жаловаться!": "I will complain!",
    "Одна звезда!": "One star!",
    "Ноги моей тут не будет. До завтра.": "I'm never coming back. See you tomorrow.",
    "Безобразие!!": "Outrageous!!",
    "Я только гляну…": "Just having a look…",
    "Это не мой размер!": "This isn't my size!",
    "На фото было другое 😤": "It looked different in the photo 😤",
    "Спасибо!": "Thank you!",
    "Наконец-то!": "Finally!",
    "Донесу не открывая. Шучу.": "I'll get it home unopened. Kidding.",
    "Внученька, я заказала… что-то…": "Dearie, I ordered… something…",
    "Мне одну. Ну, пять. Ну, посмотрим": "Just one. Well, five. Well, we'll see",
    "Я по QR. Сейчас найду. Сейчас…": "I have a QR. One second. One second…",
    "А пакетик дадите? А бесплатно?": "Got a bag? A free one?",
    "Заказ на жену. Паспорт на меня. Жена не в курсе": "Wife's order. My passport. She doesn't know",
    "Код удалил. Думал, мошенники": "Deleted the code. Thought it was scammers",
    "Вы же меня помните, я вчера орал": "You remember me, I yelled here yesterday",
    "Милок, мне внук заказал. Не сказал что": "My grandson ordered it. Didn't say what",
    "Я только спросить. И забрать. И посидеть": "Just a question. And a pickup. And a sit-down",
    "Ну это… такое…": "Well, it's… you know…",
    "Ай, сама вспомню. Завтра.": "Oh, I'll remember it myself. Tomorrow.",
    "Я на минуточку. Всё перемеряю.": "Just a minute. I'll try it all on.",
    "Мне восемь коробок. Семь — на возврат": "Eight boxes for me. Seven are going back",
    "Сейчас всё-всё перемеряю!": "I'm trying on every single thing!",
    "Всё не подошло! Оформляйте!": "Nothing fits! Process it!",
    "Я в соседний пойду! Там фиолетовые вежливые!": "I'll go next door! The purple ones are polite!",
    "Вы вообще работаете или живёте тут?": "Do you work here or just live here?",
    "Я сниму про вас рилс!": "I'm making a reel about you!",
    "Зеркало у вас полнит": "Your mirror makes me look fat",
    "Оформите возврат!": "I want to return this!",
    "Я его почти не носил": "I've barely worn it",
    "Пять звёзд. Мысленно": "Five stars. In my head",
    "Ого, даже не помято": "Wow, not even dented",

    # ---------- Магазин, еда, дом ----------
    "Отвечать клиентам матом": "Swear back",
    "Злой клиент? 50/50: уважение улицы или жалоба на лексику.": "Angry customer? 50/50: street respect or a complaint about your language.",
    "Микрофон для репа": "Rap microphone",
    "Записывай фристайл прямо на стойке. +5% к флоу (скорости). Иногда клиенты снимают сторис (+20₽).":
        "Record freestyles at the counter. +5% flow (speed). Sometimes customers post a story (+20 ₽).",
    "Карта «Тройка»": "Bus pass",
    "На работу не пешком: каждый день +20 секунд к смене.": "No more walking to work: +20 seconds to every shift.",
    "🧀 Чача с сырком": "🧀 Moonshine & cheese snack",
    "40 секунд клиенты злятся медленнее. Мир слегка плывёт.": "Customers lose patience slower for 40 seconds. The world sways a bit.",
    "🌿 Одноразка с укропом": "🌿 Dill-flavoured vape",
    "30 секунд бегаешь быстрее. В туалет захочется вдвое скорее.": "Run faster for 30 seconds. You'll need the toilet twice as soon.",
    "😴 Лечь спать": "😴 Go to bed",
    "Как взрослый. Без последствий.": "Like an adult. No consequences.",
    "🍺 Бухать": "🍺 Get hammered",
    "Утром на клиентов плевать, но ноги ватные.": "Tomorrow customers won't bother you, but your legs will.",
    "🍺 Голова гудит. Клиенты бесят меньше, ноги идут медленнее.": "🍺 Your head is buzzing. Customers annoy you less, legs move slower.",
    "💨 Шиша с пацанами": "💨 Hookah with the boys",
    "Утром ещё отпускает: дофамин на первую минуту.": "Still glowing in the morning: dopamine for the first minute.",
    "💨 Со вчера ещё держит. Дофамин на минуту — жми [R].": "💨 Still glowing from last night. A minute of dopamine — press [R].",
    "🎬 Кинчик до двух ночи": "🎬 Movie until late",
    "Проспишь 15 секунд смены, зато под впечатлением.": "You'll oversleep 15 seconds of the shift, but what a film.",
    "🎬 Проспал. Смена на 15 секунд короче, зато кино было огонь.": "🎬 Overslept. The shift is 15 seconds shorter, but the film was fire.",

    # ---------- Мемы ----------
    "Кот увидел цену доставки": "The cat saw the delivery fee",
    "Когда заказал XS, а пришло ХЗ": "Ordered XS, received WTF",
    "Очередь в ПВЗ 31 декабря в 20:59": "The pickup queue on December 31st at 8:59 p.m.",
    "«Я на минутку» — минутка (48 коробок)": "“Just a minute” — the minute (48 boxes)",
    "Курьер и надпись «хрупкое»: история вражды": "Courier vs. “fragile”: a history of violence",
    "Зарплата пришла → зарплата ушла на возвраты": "Payday came → payday went on returns",
    "Штраф за то, что штрафов мало": "Fined for not having enough fines",
    "Пёс охраняет ячейку Б4 лучше тебя": "This dog guards cell B4 better than you do",
    "Ночная смена. Товар не сходится. Опять.": "Night shift. Stock doesn't add up. Again.",
    "Примерил перчатки. Вернул перчатки. Купил перчатки.": "Tried on gloves. Returned gloves. Bought gloves.",
    "«Код не пришёл» — гимн ПВЗ": "“I didn't get the code” — our national anthem",
    "Энергетик на перекуре — это ЗОЖ, если быстро": "An energy drink on a smoke break is wellness if you're quick",
    "Записал реп на стойке. Клиент поставил 1 звезду. Хейтеры.": "Recorded a track at the counter. Customer gave 1 star. Haters.",
    "Бабушка заказала «что-то». Крокодил начался.": "Granny ordered “something”. Let the charades begin.",
    "Фиолетовый ПВЗ через дорогу опять переманивает": "The purple place across the road is poaching again",
    "Чехол на Poco X7 Pro Max 48px — валюта улиц": "Poco X7 Pro Max 48px cases: street currency",
    "Стул для сотрудника: 1 шт. Сотрудников: 1. Сидеть: штраф": "Staff chairs: 1. Staff: 1. Sitting: fined",
    "Рейтинг упал, потому что вы на него посмотрели": "The rating dropped because you looked at it",
    "Тимбилдинг: вся команда (ты) разгружает газель": "Team building: the whole team (you) unloads the van",
    "Горят сроки, склад и немножко ты": "On fire: deadlines, the stockroom and a bit of you",
    "«Паспорт дома, но я его наизусть знаю»": "“My passport's at home, but I know it by heart”",
    "47 пар носков. Возврат: 93 носка. Где носок?": "47 pairs of socks. Returned: 93 socks. Where's the sock?",

    # ---------- Товары бабушки ----------
    "Носки, 47 пар": "Socks, 47 pairs", "что-то тёплое… много… мужу…": "something warm… lots of it… for my husband…",
    "Эпилятор": "Epilator", "жужжит и делает больно…": "it buzzes and it hurts…",
    "Чехол Poco X7 Pro Max 48px": "Poco X7 Pro Max 48px case", "на телефон… как у внука…": "for a phone… like my grandson's…",
    "Садовый гном": "Garden gnome", "маленький мужичок… для дачи…": "a little fella… for the garden…",
    "Термос": "Thermos", "чтоб чай не остывал в поликлинике…": "keeps tea hot at the doctor's…",
    "Пряжа, 3 мотка": "Yarn, 3 balls", "нитки… свитер коту вязать…": "threads… to knit the cat a jumper…",
    "Тонометр": "Blood pressure monitor", "давление мерить… ну вы поняли…": "for my pressure… you know the one…",
    "Дрель-шуруповёрт": "Cordless drill", "соседа воспитывать… по утрам…": "to teach next door manners… at dawn…",
    "Блёсны, набор 12 шт.": "Fishing lures, set of 12", "блестит… дед просил… с крючком…": "it's shiny… for grandad… has a hook…",
    "Наклейки «Спасибо деду»": "“Thanks, Grandad” stickers", "клеить… на «Ладу»… красивое…": "to stick… on the Lada… pretty…",
    "Массажёр для шеи": "Neck massager", "жужжит… но для шеи!..": "it buzzes… but for the neck!..",

    # ---------- Звания ----------
    "Стажёр склада": "Stockroom Trainee",
    "🥉 Стажёр склада": "🥉 Stockroom Trainee",
    "🥈 Кладовщик 3 разряда": "🥈 3rd Class Storekeeper",
    "🥇 Мастер выдачи": "🥇 Handover Master",
    "👑 Легенда синей империи": "👑 Legend of the Blue Empire",
    "👑 Легенда фиолетовой империи": "👑 Legend of the Purple Empire",

    # ---------- Ночные камеры ----------
    "Напарник Санёк что-то прячет в шкафчик. Похоже на чехол Poco X7 Pro Max 48px.": "Your partner Sanyok hides something in a locker. Looks like a Poco X7 Pro Max 48px case.",
    "Санёк выходит из зала. Куртка шуршит скотчем. На улице +27.": "Sanyok leaves. His jacket rustles like tape. It's 27 °C outside.",
    "Санёк «проверяет вес» коробки у себя в рюкзаке. Уже минут двадцать.": "Sanyok is “weighing” a box in his backpack. For twenty minutes.",
    "Коробка сама едет к служебному выходу. Под ней — кроссовки Санька.": "A box slides to the staff exit by itself. Under it: Sanyok's trainers.",
    "Санёк клеит на товар стикер «Санёк». Аргументирует: «Тут же написано».": "Sanyok puts a “Sanyok” sticker on an item. “See? It says so right here.”",
    "Курьер зевает 14 секунд подряд. Впечатляет, но не улика.": "The courier yawns for 14 seconds. Impressive, but not evidence.",
    "Кот. Просто кот. Откуда в ПВЗ кот?": "A cat. Just a cat. Why is there a cat?",
    "Вы залипаете в телефон. Это улика, но против вас.": "You, glued to your phone. Evidence, but against you.",
    "Бабушка кормит сканер печеньем. Сканер не против.": "Granny feeds the scanner a biscuit. The scanner doesn't mind.",
    "Клиент 40 минут ищет QR-код. Находит себя.": "A customer searches for the QR code for 40 minutes. Finds himself.",
    "Шопоголичка примеряет штору примерочной. Сидит неплохо.": "The shopaholic tries on the fitting room curtain. Suits her.",
    "Менеджер штрафует огнетушитель за красный цвет.": "The manager fines the fire extinguisher for being red.",
    "Вы шепчете коробке «всё будет хорошо». Коробка помята.": "You whisper “it'll be okay” to a box. The box is dented.",
    "Пустой зал. Кто-то всё равно спрашивает, где его заказ.": "An empty room. Somebody is still asking where their order is.",

    # ---------- События и гараж ----------
    "🤝 Санёк предлагает долю": "🤝 Sanyok offers you a cut",
    "Санёк отвёл вас к мусорке: туда камера не достаёт. «Я всё равно выношу. А вдвоём это уже коллектив». После смены он ждёт в гараже.":
        "Sanyok takes you behind the bins, where the camera can't see. “I'm nicking stuff anyway. Two of us make it teamwork.” He'll be in his garage after the shift.",
    "⚱ Посылка без адресата": "⚱ Parcel with no recipient",
    "Внутри урна. По накладной это Саша, тот самый, с вашего бейджа. Хранение 5 дней, потом возврат отправителю. Отправитель — вы.":
        "There's an urn inside. The waybill says it's Sasha, the one from your name badge. Kept for 5 days, then returned to sender. The sender is you.",
    "📞 Димон просит в долг": "📞 Dimon needs a loan",
    "«Братан, выручай, 2 000 до понедельника. Тут белые ночи, вообще не видно, когда понедельник». За окном декабрь.":
        "“Bro, help me out, 2,000 till Monday. It's white nights here, you can't even tell when it's Monday.” It is December.",
    "👖 Всемирный день грязнулек": "👖 World Baddie Day",
    "Сегодня придут пять подряд. Газель везёт букеты от тех, кто «с такими не связывается». Клининг взял отгул по любви. Чистый пол к концу смены: +1000 ₽.":
        "Five in a row today. The van is full of bouquets from guys who “don't go for that type”. The cleaner took a day off for love. Clean floor by the end of the shift: +1,000 ₽.",
    "📝 Тайный покупатель": "📝 Mystery shopper",
    "Приложение предупредило: сегодня придёт человек с блокнотом. Улыбнитесь ему [R], пока он стоит у окна, и получите 200 ₽. Для улыбки нужен дофамин: рилсы в телефоне [Q].":
        "The app has warned you: someone with a notebook is coming today. Smile at them [R] while they're at the window and get 200 ₽. Smiling takes dopamine: watch reels on your phone [Q].",
    "🐈 Кот из камеры 07:45": "🐈 The cat from the 07:45 footage",
    "На складе кот. Ложится на коробку, и пока он лежит, её не взять. Погладите — будет дофамин, а кот уйдёт. Когда сам решит.":
        "There's a cat in the stockroom. It lies on a box, and while it's there you can't take it. Pet it and you get dopamine, and the cat leaves. When it feels like it.",
    "🥞 Поминки у соседей": "🥞 Wake next door",
    "За стеной поминки, вам передали блинов. На блинах вы сегодня ходите на четверть быстрее. Соседи сказали, что на ваши тоже придут.":
        "There's a wake next door and they've sent pancakes. You walk a quarter faster on pancakes today. The neighbours say they'll come to yours too.",
    "📱 Блогер": "📱 The blogger",
    "Придёт блогер снимать, как вы работаете. Выдадите без ошибок: +0,2 ★. Ошибётесь или заставите ждать — выйдет ролик «ПВЗ АД», и клиентов до конца смены станет вдвое больше. Всем интересно.":
        "A blogger is coming to film you at work. No mistakes: +0.2 ★. Slip up or make them wait and the “PICKUP HELL” video goes live, doubling the customers until the end of the shift. Everyone's curious.",
    "👴 Дед из базы 2019 года": "👴 Grandpa from the 2019 database",
    "В базе он отмечен как «выдан», с 2019 года. Сам он считает, что ждёт заказ. Паспорта нет: «Он со мной остался». Выдадите — доплатит 100 ₽ монетами.":
        "The database has had him marked “released” since 2019. He thinks he's waiting for an order. No ID: “It stayed with me.” Serve him and he'll add 100 ₽ in coins.",
    "📹 Санёк попался": "📹 Sanyok got caught",
    "Санёк смотрит прямо в камеру и медленно подносит палец к губам. Палец тоже не его.":
        "Sanyok looks straight into the camera and slowly raises a finger to his lips. The finger isn't his either.",
    "🚨 Обыск": "🚨 Police search",
    "Палево 100%. Пришли трое, четвёртый снимает рилс. Забирают все чехлы и 10% денег. Санёк проходит как свидетель и просит скинуть видео.":
        "Heat 100%. Three came in, the fourth is filming a reel. They take all the cases and 10% of your money. Sanyok is a witness and asks for a copy of the video.",
    "🚨 Обыск, но с Саньком": "🚨 Police search, but with Sanyok",
    "Палево 100%, в дверях трое. Санёк выходит вперёд: «Это всё моё. И это моё. И вот это тоже теперь моё». Услуга засчитана.":
        "Heat 100%, three men at the door. Sanyok steps forward: “All of this is mine. That's mine. And that's mine now too.” The favour is repaid.",
    "📱 Два чехла ваши. Санёк пожал руку. Проверьте часы.": "📱 Two cases are yours. Sanyok shook your hand. Check your watch.",
    "📹 Приложение выписало Саньку премию за участие в расследовании. Больше вашей.":
        "📹 The app gave Sanyok a bonus for assisting the investigation. Bigger than yours.",
    "🤝 Санёк должен вам услугу. Записал на руке. На вашей.": "🤝 Sanyok owes you a favour. He wrote it on his hand. On yours, actually.",
    "В долю: 2 чехла, палево +10%": "Take the cut: 2 cases, heat +10%",
    "Сдать: +50 ₽ и +0,1 ★": "Report him: +50 ₽ and +0.1 ★",
    "Сдать: награда за находку и +0,1 ★": "Report him: finder's reward and +0.1 ★",
    "Промолчать: Санёк будет должен": "Say nothing: Sanyok will owe you",
    "Хранить: ячейка занята навсегда, часть штрафов на Сашу": "Keep him: one cell gone for good, some fines go to Sasha",
    "⚱ Саша занял ячейку. Первый глупый штраф каждой смены теперь его.":
        "⚱ Sasha has a cell now. The first silly fine of every shift is his.",
    "Вернуть отправителю: −100 ₽ и +0,2 ★": "Return to sender: −100 ₽ and +0.2 ★",
    "⚱ Доставлено вам. Урна стоит дома на холодильнике и осуждает.": "⚱ Delivered to you. The urn sits on your fridge and judges.",
    "Поставить на стойку: +700 ₽ и +0,1 ★": "Put him on the counter: +700 ₽ and +0.1 ★",
    "⚱ Клиенты скинулись на венок. Венок был по акции, сдача ваша.":
        "⚱ Customers chipped in for a wreath. It was on sale, keep the change.",
    "Дать 2 000 ₽": "Lend 2,000 ₽",
    "📞 Голосовое на восемь минут: семь минут «спасибо» и минута дыхания.":
        "📞 An eight-minute voice message: seven of “thanks” and one of breathing.",
    "Не давать": "Refuse",
    "📞 Димон ответил «понял» с точкой. Точка была лишняя.": "📞 Dimon replied “ok.” with a full stop. The full stop hurt.",
    "Достать тряпку": "Get the mop",
    "🧻 Тряпка заступила на смену. У неё оклад.": "🧻 The mop is on shift. It gets a salary.",
    "Репетировать улыбку": "Rehearse the smile",
    "📝 Зеркало поставило вашей улыбке 4 звезды.": "📝 The mirror gave your smile 4 stars.",
    "Принять кота на баланс": "Add the cat to inventory",
    "🐈 Кот оформлен. Должность: старший. Над вами.": "🐈 The cat is hired. Position: supervisor. Yours.",
    "Съесть за упокой": "Eat to his memory",
    "🥞 Блины тёплые. Покойный, говорят, был быстрый.": "🥞 Still warm, the pancakes. The deceased was quick, they say.",
    "Поправить бейдж": "Straighten your badge",
    "📱 На бейдже всё равно «Саша».": "📱 The badge still says “Sasha”.",
    "Проверить пульс на всякий случай": "Check for a pulse, just in case",
    "👴 Пульс проверили. Ваш пока есть.": "👴 Pulse checked. You still have yours.",
    "Отдать": "Hand it over",
    "🚨 Опись составлена. Понятым расписался Санёк.": "🚨 Inventory complete. Sanyok signed as the witness.",
    "Молча кивать": "Nod silently",
    "🤝 Отмазал. Теперь вы в расчёте, палево 50%.": "🤝 He covered for you. You're even now, heat 50%.",
    "🎁 Мистери-бокс": "🎁 Mystery box",
    "Внутри от 0 до 800 ₽. Иногда внутри Санёк.": "Holds 0 to 800 ₽. Sometimes holds Sanyok.",
    "🔧 «Почти новый» сканер": "🔧 “Nearly new” scanner",
    "Возвраты вдвое быстрее. Сканер ваш, с прошлой недели.": "Returns twice as fast. It's your scanner, from last week.",
    "📄 Справка «Был на смене»": "📄 “Was at work” certificate",
    "Отменит штрафы конца смены, один раз. Подпись: Саша.": "Cancels end-of-shift fines, once. Signed: Sasha.",
    "Не обращайте внимания, я просто записываю": "Don't mind me, just taking notes",
    "Всем привет, мы на дне! То есть в ПВЗ": "Hi guys, we've hit rock bottom! I mean, a pickup point",
    "Паспорт? Он со мной остался. Там": "ID? It stayed with me. Over there",
    "«Поко упал на фоне заявлений. Каких — не скажу»": "“Poco fell on the news. What news, I won't say”",
    "«Рынок на дне. Мы под ним, это гараж»": "“The market hit the floor. We're under it, it's a garage”",
    "«Аналитики ждут роста. Аналитики — это я и Толян»": "“Analysts expect growth. The analysts are me and Tolyan”",
    "«Гололёд. Люди падают, телефоны падают, чехлы растут»": "“Icy out. People fall, phones fall, cases rise”",
    "«Берут плохо. У людей телефоны кончились, одни кредиты»": "“Slow sales. People are out of phones, only loans left”",
    "🕵 По залу ходит проверяющий в штатском. Воровать вдвое опаснее.":
        "🕵 A plain-clothes inspector is about. Stealing is twice as risky.",
    "📄 Справка принята. По документам на смене был Саша. Штраф отменён.":
        "📄 Certificate accepted. On paper, Sasha worked today. Fine cancelled.",
    "📱 «Рынок не резиновый. Чехлы резиновые, а рынок нет». Дальше дешевле, палево +5%.":
        "📱 “Cases stretch. The market doesn't.” Cheaper from here, heat +5%.",
    "🔧 Сканер узнал вас и пискнул. Возвраты вдвое быстрее.": "🔧 The scanner recognised you and beeped. Returns are twice as fast.",
    "📄 Справка настоящая. Ненастоящий тут Саша.": "📄 The certificate is real. It's Sasha who isn't.",
    "🎁 Внутри был Санёк. Сказал «занято» и закрылся.": "🎁 Sanyok was inside. He said “occupied” and shut the lid.",
    "🎁 Внутри {0} ₽ и чужой чек.": "🎁 Inside: {0} ₽ and somebody else's receipt.",
    "📝 Блокнот закрылся. Вы записаны как «серая масса, слева».": "📝 The notebook closed. You're down as “grey mass, left”.",
    "📱 Ролик «ПВЗ без жертв» набрал 12 просмотров. Скучно. +0.2 ★": "📱 “Pickup, no casualties” got 12 views. Boring. +0.2 ★",
    "📱 Ролик «ПВЗ АД» завирусился. Клиентов вдвое больше: всем интересно.":
        "📱 “PICKUP HELL” went viral. Twice the customers: everyone's curious.",
    "👴 Дед доплатил монетами. Монеты холодные, две штуки. С глаз. +100 ₽": "👴 Grandpa added two coins. Cold ones. Off his eyes. +100 ₽",
    "👴 Дед не дождался. Сказал, теперь он вас подождёт. Там.": "👴 Grandpa gave up waiting. Says he'll wait for you now. Over there.",
    "📝 Записал: «улыбался до последнего». Он пишет некрологи, но платят одинаково. +200 ₽":
        "📝 Wrote: “smiled to the end”. He writes obituaries, but it pays the same. +200 ₽",
    "⚱ {0}. Штраф выписали Саше. Ему всё равно.": "⚱ {0}. The fine went to Sasha. He doesn't mind.",
    "👖 Праздник прошёл. Пол остался. Премии за чистоту нет.": "👖 The party's over. The floor remains. No bonus for cleanliness.",
    "👖 Пол сухой, парни влюблены. Премия +1000 ₽": "👖 Dry floor, guys in love. Bonus +1,000 ₽",
    "🐈 Кот смотрит. Свидетелей двое: он и его совесть, а у него её нет.":
        "🐈 The cat is watching. A witness with no conscience is still a witness.",
    "Поздороваться с Сашей": "Say hi to Sasha",
    "⚱ Саша промолчал. На смене он был такой же.": "⚱ Sasha said nothing. He was like that on shift too.",
    "Кот решает, уходить ли": "The cat is considering leaving",
    "Погладить кота": "Pet the cat",
    "🐈 Мурчит. Дофамин на 45 секунд. Уйдёт, когда закончит думать.":
        "🐈 Purring. Dopamine for 45 seconds. It'll go when it's done thinking.",
    "🔧 [{0}]  К Саньку в гараж. Чехол сегодня по {1} ₽, у вас {2}. Палево {3}%":
        "🔧 [{0}]  Sanyok's garage. A case goes for {1} ₽ today, you have {2}. Heat {3}%",
    "гараж санька": "sanyok's garage",
    "На счету {0} ₽, чехлов {1}. Палево {2}%: с 50% по залу ходит проверяющий, на 100% обыск.":
        "You have {0} ₽ and {1} cases. Heat {2}%: an inspector turns up at 50%, a police search at 100%.",
    "[1]  Продать чехол: +{0} ₽": "[1]  Sell a case: +{0} ₽",
    "Сделка на сегодня была. Санёк устал считать.": "You've had today's deal. Sanyok is tired of counting.",
    "И одна сделка за вечер:": "And one deal per evening:",
    "Уже есть": "Owned",
    "Домой, пока не приехали →": "Home, before they show up →",
    "Димон вернул долг до копейки. Чехлами Poco X7 Pro Max 48px.": "Dimon paid back every kopeck. In Poco X7 Pro Max 48px cases.",
    "Димон помнит, что вы не заняли. Поздравил, подписался «номер скрыт».":
        "Dimon remembers you didn't lend. He sent congratulations, signed “number withheld”.",

    # ---------- События: вторая партия ----------
    "👪 Глава 2. «Семья»":
        "👪 Chapter 2. “Family”",
    "Приложение заметило, что у вас есть деньги, и теперь вы ему родной. Каждую смену без происшествий оно будет давать задание. «Отказаться можно. Мы запомним».":
        "The app noticed you have money, so now you are family. On every uneventful shift it will hand you a task. “You may refuse. We will remember.”",
    "Обнять телефон":
        "Hug the phone",
    "👪 Телефон обнял в ответ. Списалось 0 ₽, но с намёком.":
        "👪 The phone hugged you back. Charged 0 ₽, but with a hint.",
    "🔎 Глава 3. «Кто такой Саша»":
        "🔎 Chapter 3. “Who is Sasha”",
    "Бейдж, бутерброд, подпись в журнале. Саша был тут до вас и что-то прятал. По одной записке за смену, на нижних полках стеллажей. Всего их восемь.":
        "The badge, the sandwich, the signature in the log. Sasha was here before you and kept hiding things. One note per shift, on the bottom shelves of the racks. Eight in all.",
    "Посмотреть под полками":
        "Look under the shelves",
    "🔎 Под полками нашлись пыль, тапок и дурное предчувствие.":
        "🔎 Under the shelves: dust, a slipper and a bad feeling.",
    "🟣 Глава 4. «Конкуренты»":
        "🟣 Chapter 4. “Competition”",
    "VILBERIS напротив раздаёт за визит по пакету. Теперь ваши клиенты смотрят в окно и злятся на десятую часть быстрее. Пакет, говорят, хороший, с ручками.":
        "VILBERIS across the road gives out a free bag per visit. Your customers now stare out of the window and get angry a tenth faster. They say it is a good bag, with handles.",
    "Тоже хотеть пакет":
        "Want the bag too",
    "🟣 Сходили на разведку. Пакет взяли. Он порвался, но красиво.":
        "🟣 You went to scout. Took a bag. It tore, but beautifully.",
    "🧳 Глава 5. «Чемодан»":
        "🧳 Chapter 5. “The suitcase”",
    "Приложение увидело ваш счёт и предлагает остаться навсегда. В пакет входят кружка «Я тут живу», место на доске и на кладбище. Второе с видом на первое.":
        "The app has seen your balance and offers you to stay forever. The package includes an “I live here” mug, a spot on the wall of fame and one at the cemetery. The second overlooks the first.",
    "Сказать «подумаю»: +1000 ₽ на размышления":
        "Say “I will think”: +1000 ₽ for thinking",
    "🧳 Аванс пришёл. Думать разрешили только о хорошем.":
        "🧳 The advance arrived. Only good thoughts are allowed.",
    "Взять кружку: +0,3 ★":
        "Take the mug: +0.3 ★",
    "🧳 Кружка протекает. Поддержка ответила: «Она скучает».":
        "🧳 The mug leaks. Support says: “It misses you.”",
    "🎖 Повышение до «старшего»":
        "🎖 Promoted to “senior”",
    "Вас повышают. Подчинённых нет, зарплата та же, зато вы отвечаете за чужие ошибки. Чужих тоже нет, поэтому штрафы сегодня в полтора раза больше. Премия 500 ₽ сразу.":
        "You are being promoted. No subordinates, same pay, but you answer for other people’s mistakes. There are no other people, so today’s fines are half as big again. A 500 ₽ bonus right away.",
    "Согласиться: +500 ₽, штрафы ×1,5":
        "Accept: +500 ₽, fines ×1.5",
    "🎖 Вы старший. Самый старший из одного.":
        "🎖 You are the senior one. The most senior of one.",
    "Отказаться":
        "Refuse",
    "🎖 Отказ записан как «боится ответственности». Зато честно.":
        "🎖 Recorded as “afraid of responsibility”. At least it is honest.",
    "📋 Инспекция труда":
        "📋 Labour inspection",
    "Пришёл инспектор: проверить, оформлены ли сотрудники. Вы оформлены как Саша. Санёк не оформлен вовсе и медленно садится в коробку.":
        "An inspector came to check that the staff are registered. You are registered as Sasha. Sanyok is not registered at all and is slowly climbing into a box.",
    "Закрыть коробку: Санёк будет должен":
        "Close the box: Sanyok will owe you",
    "📋 Инспектор забрал свой заказ. Санёк просидел в коробке до обеда и попросил ещё.":
        "📋 The inspector collected his own order. Sanyok sat in the box till noon and asked for more.",
    "Показать Санька: +300 ₽ и −0,1 ★":
        "Show him Sanyok: +300 ₽ and −0.1 ★",
    "📋 Премия за честность. Санёк назвался Сашей. Инспектор записал второго.":
        "📋 A bonus for honesty. Sanyok said his name was Sasha. The inspector wrote down a second one.",
    "🔦 Отключили свет":
        "🔦 Power cut",
    "За свет не платили с 2019 года, и это наконец заметили. Работаем с фонариком телефона. Штраф за телефон при клиентах никто не отменял.":
        "Nobody has paid for electricity since 2019 and someone finally noticed. Work by the light of your phone. The fine for using a phone near customers still applies.",
    "Включить фонарик":
        "Turn on the torch",
    "🔦 Заряда 100%. У телефона, не у вас.":
        "🔦 Battery at 100%. The phone’s, not yours.",
    "📻 Рация Марины ответила":
        "📻 Marina’s radio replied",
    "Рация молчала шесть лет, Марина носила её для солидности. Сегодня оттуда сказали: «Принято. Это Саша. Вынеси мусор».":
        "The radio had been silent for six years, Marina wore it for authority. Today it said: “Copy that. This is Sasha. Take out the rubbish.”",
    "Вынести мусор: −20 сек смены":
        "Take it out: −20 s of the shift",
    "📻 В мусоре лежала 1000 ₽ и список «кому верить». Список пустой.":
        "📻 There was 1000 ₽ in the rubbish and a list, “who to trust”. The list is blank.",
    "Выключить рацию":
        "Switch the radio off",
    "📻 Выключили. Ответила: «Принято».":
        "📻 You switched it off. It replied: “Copy that.”",
    "💐 Свадьба в ПВЗ":
        "💐 A wedding at the pickup point",
    "Он познакомился с ней в вашей очереди. Очередь стояла четыре дня. Гости с цветами идут за заказами разом, злятся вполовину медленнее и платят чуть щедрее. Горько.":
        "He met her in your queue. The queue lasted four days. The guests come with flowers, all at once, get angry half as fast and pay a little more. Kiss the bride.",
    "Крикнуть «Горько!»":
        "Shout “Kiss!”",
    "💐 Букет поймал терминал оплаты. Следующий он.":
        "💐 The card terminal caught the bouquet. It is next.",
    "🖼 Доска почёта":
        "🖼 Wall of fame",
    "Вы лучший сотрудник месяца из одного. Приложение дарит 1500 ₽ на рамку. Рамка стоит 1499. Сдачу велено сдать.":
        "You are employee of the month, out of one. The app gives you 1500 ₽ for a frame. The frame costs 1499. You must return the change.",
    "Купить рамку: +0,3 ★ и 1 ₽":
        "Buy the frame: +0.3 ★ and 1 ₽",
    "🖼 Повесили. В рамке фото Саши: другого в базе нет.":
        "🖼 It is up. The photo is of Sasha: there is no other in the database.",
    "Оставить деньги: +1500 ₽ и −0,1 ★":
        "Keep the money: +1500 ₽ and −0.1 ★",
    "🖼 На доске пустое место с подписью «он знает за что».":
        "🖼 An empty spot on the wall reads “he knows what for”.",
    "🖤 Чёрная пятница":
        "🖤 Black Friday",
    "Сегодня среда, но скидкам всё равно. Коробок вдвое больше, клиенты идут чаще, выплаты в полтора раза выше. Одна из коробок дышит. Поставьте её на полку, за ней придут.":
        "It is Wednesday, but the discounts do not care. Twice the boxes, more customers, pay is half as high again. One of the boxes is breathing. Shelve it, someone will come for it.",
    "Размять спину":
        "Stretch your back",
    "🖤 Спина хрустнула. Записана как бой товара.":
        "🖤 Your back cracked. Logged as damaged goods.",
    "🪦 Похороны кулера":
        "🪦 Funeral of the water cooler",
    "Кулер отмучился. В начале смены объявят минуту молчания: 60 секунд не выдавать заказы и не разговаривать с клиентами. Дотерпите — +0,2 ★. Он бы дотерпел.":
        "The cooler has passed on. Early in the shift there will be a minute of silence: 60 seconds without handing over orders or talking to customers. Last it out for +0.2 ★. It would have.",
    "Снять кепку":
        "Take off your cap",
    "🪦 Кепки нет. Сняли бейдж. Стало легче.":
        "🪦 You have no cap. You took off the badge. It felt lighter.",
    "🎂 Юбилей ПВЗ":
        "🎂 The pickup point’s anniversary",
    "Точке десять лет. Привезли торт, на нём свечи: по одной за каждого уволенного. Торт не видно.":
        "The place is ten years old. A cake arrived with candles, one for every employee fired. You cannot see the cake.",
    "Зажечь все: +1500 ₽ и пожарные на 30 сек":
        "Light them all: +1500 ₽ and firemen for 30 s",
    "🎂 Пожарные потушили торт. Один купил чехол. +1500 ₽ на ремонт торта.":
        "🎂 The firemen put out the cake. One bought a case. +1500 ₽ to repair the cake.",
    "Съесть молча: +0,2 ★":
        "Eat in silence: +0.2 ★",
    "🎂 Ваша свеча уже стояла. С краю, новая.":
        "🎂 Your candle was already there. At the edge, brand new.",
    "🤒 Приложение заболело":
        "🤒 The app is ill",
    "У приложения температура сервера 39. Сегодня ваши штрафы приходят другим людям, а вам — чужие благодарности. Один день счастья. Больничный оно себе не дало.":
        "The app has a server temperature of 39. Today your fines go to other people and you get someone else’s thanks. One happy day. It refused itself sick leave.",
    "Пожелать ему болеть подольше":
        "Wish it a long illness",
    "🤒 «Спасибо за заботу». Пришло и вам, и ему.":
        "🤒 “Thank you for caring.” Delivered to both of you.",
    "🪟 Коллекторы открыли окно":
        "🪟 The debt collectors opened a window",
    "Коллекторы Данила устали ждать и открыли у вас своё окошко. Клиентов на четверть меньше: у каждого просят поручительство. Оставшиеся вежливы и доплачивают, лишь бы уйти.":
        "Danil’s debt collectors got tired of waiting and opened a hatch at your place. A quarter fewer customers: each is asked to act as guarantor. The rest are polite and pay extra just to leave.",
    "Не подписывать ничего":
        "Sign nothing",
    "🪟 Подписали за вас. Почерк Санька.":
        "🪟 Someone signed for you. It is Sanyok’s handwriting.",
    "🧊 Холодильник открыли":
        "🧊 The fridge has been opened",
    "Внутри бухгалтерия. Живая. С 2019 года сидит и считает, никто не сказал, что можно домой. Говорит, вам недоплатили за сверхурочные.":
        "Accounting is inside. Alive. She has been counting in there since 2019, nobody told her she could go home. She says you were underpaid for overtime.",
    "Взять сверхурочные: +2000 ₽":
        "Take the overtime: +2000 ₽",
    "🧊 Выдала наличными. Купюры холодные, зато свежие.":
        "🧊 Paid in cash. The notes are cold but fresh.",
    "Отпустить её домой: +0,5 ★":
        "Let her go home: +0.5 ★",
    "🧊 Вышла, посмотрела на улицу и вернулась. Попросила закрыть дверцу.":
        "🧊 She stepped out, looked at the street and went back in. Asked you to shut the door.",
    "🧠 Баба Зина всё вспомнила":
        "🧠 Granny Zina remembers everything",
    "Сегодня бабушки помнят всё: свой заказ, чужие заказы, ваш пароль и где вы были в четверг. Придут четыре. «Крокодил» отменяется.":
        "Today the grannies remember everything: their order, other people’s orders, your password and where you were on Thursday. Four will come. No charades.",
    "Сменить пароль":
        "Change the password",
    "🧠 «Новый тоже слабый», — сказала баба Зина.":
        "🧠 “The new one is weak too,” said Granny Zina.",
    "🪪 Вы — Саша":
        "🪪 You are Sasha",
    "Приложение окончательно вас перепутало. Все штрафы этой смены выписаны Саше. Осторожно: Саша — это вы, но только по документам.":
        "The app has finally mixed you up for good. All of today’s fines go to Sasha. Careful: Sasha is you, but only on paper.",
    "Откликнуться на «Саша»":
        "Answer to “Sasha”",
    "🪪 Откликнулись двое.":
        "🪪 Two people answered.",
    "⏰ Посылка тикает":
        "⏰ A ticking parcel",
    "Одна из посылок тикает. На этикетке «не кантовать, не вскрывать, не паниковать». Третье уже нарушено.":
        "One of the parcels is ticking. The label says “do not tip, do not open, do not panic”. The third has been violated.",
    "Вынести к мусорке: −15 сек смены":
        "Carry it to the bins: −15 s of the shift",
    "⏰ Вынесли, легли, ждёте. Зазвонил будильник. Мусорка проснулась.":
        "⏰ You carried it out, lay down and waited. An alarm clock rang. The bins woke up.",
    "Вскрыть: −30 ₽":
        "Open it: −30 ₽",
    "⏰ Внутри будильник. Он опоздал на смену, штраф пополам.":
        "⏰ An alarm clock. It was late for its shift, you split the fine.",
    "📏 Гробовщик снимает мерки":
        "📏 The undertaker is measuring",
    "Похоронный дом съехал, а мастер остался. Просит постоять смирно: «Мне для статистики». Сантиметр у него уже на вашей шее.":
        "The funeral parlour moved out, the craftsman stayed. He asks you to stand still: “It’s for statistics.” His tape is already round your neck.",
    "Постоять смирно: −10 сек, +120 ₽ задатка":
        "Stand still: −10 s, +120 ₽ deposit",
    "📏 «Пока скидка», — сказал он и записал вас карандашом.":
        "📏 “Discount for now,” he said and wrote you down in pencil.",
    "Не стоять":
        "Do not stand still",
    "📏 «Ничего, я на глаз». Глаз у него намётан.":
        "📏 “Never mind, I’ll eyeball it.” He has a good eye.",
    "🚶 Живая очередь":
        "🚶 A living queue",
    "Клиенты сдружились и завели общий чат. Терпят вдвое дольше, но если психанёт один, от окон уйдут все. Чат называется «Поминки по посылкам».":
        "The customers made friends and started a group chat. They wait twice as long, but if one snaps, everyone leaves the windows. The chat is called “Parcel Memorial”.",
    "Попроситься в чат":
        "Ask to join the chat",
    "🚶 Заявка отклонена. Админ — бабушка.":
        "🚶 Request denied. The admin is a granny.",
    "🔫 Сканер вас просканировал":
        "🔫 The scanner scanned you",
    "Сканер признал вас товаром. Срок годности истёк, к выдаче не готов. Первые три заказа придётся выдать вручную: поймайте нужную клавишу.":
        "The scanner decided you are goods. Expired, not ready for pickup. The first three orders must be handed over manually: catch the right key.",
    "Отклеить с себя штрихкод":
        "Peel off your barcode",
    "🔫 Штрихкод не отклеился. Скидка 70%.":
        "🔫 The barcode would not come off. 70% off.",
    "🚨 Пожарная тревога":
        "🚨 Fire alarm",
    "Тревога учебная. По инструкции все остаются внутри и делают вид. Перекур и туалет сегодня — оставление поста, 50 ₽.":
        "It is a drill. The instructions say everyone stays inside and pretends. Smoke breaks and the toilet count as leaving your post today, 50 ₽.",
    "Гореть на работе":
        "Burn at work",
    "🚨 Условно вы уже сгорели. Приложение соболезнует баллами.":
        "🚨 Officially you have already burned. The app sends condolence points.",
    "📞 Возврат от вдовы":
        "📞 A widow’s return",
    "Вдова сдаёт тапки, костюм и телефон покойного. Телефон звонит. На экране приложение: спрашивает, почему он не на смене.":
        "A widow returns the slippers, suit and phone of the deceased. The phone is ringing. It is the app: asking why he is not on shift.",
    "Ответить за него: −10 сек, +0,1 ★":
        "Answer for him: −10 s, +0.1 ★",
    "📞 Приложение приняло объяснение, но попросило справку. От него.":
        "📞 The app accepted the explanation but asked for a note. From him.",
    "Сбросить: −50 ₽":
        "Hang up: −50 ₽",
    "📞 Прогул записан. Почему-то на вас.":
        "📞 Absence recorded. For some reason, yours.",
    "🤫 День тишины":
        "🤫 Day of silence",
    "Сегодня шуметь нельзя. Клиенты молчат, злятся чуть медленнее, а штрафы приходят шёпотом и вдвое меньше.":
        "No noise today. Customers keep quiet, get angry a little slower, and fines arrive in a whisper, half the size.",
    "🪪 Перепутали бейджи":
        "🪪 The badges got mixed up",
    "Прачечная вернула жилеты, бейджи внутри чужие. Приложение верит бейджу, спина тоже. До конца смены у вас умения и слабости другого сотрудника.":
        "The laundry returned the vests with the wrong badges. The app believes the badge, and so does your back. Until the shift ends you have someone else’s skills and weaknesses.",
    "Надеть что дали":
        "Wear what you got",
    "🪪 На бейдже всё равно «Саша», но другой.":
        "🪪 The badge still says “Sasha”, but a different one.",
    "👻 Газель без водителя":
        "👻 A van without a driver",
    "Коробки приедут сами: водитель ушёл в IT, а машина привыкла. Груза на треть больше, зато и претензий к «хрупкому» предъявить некому.":
        "The boxes will arrive on their own: the driver went into IT, the van is used to it. A third more cargo, but nobody to complain about “fragile”.",
    "Поздороваться с газелью":
        "Greet the van",
    "👻 Моргнула фарой. Второй нет.":
        "👻 It winked a headlight. It has no other.",
    "😇 Дней без происшествий: 1":
        "😇 Days without incident: 1",
    "Счётчик впервые показал единицу. До конца смены клиенты спокойные, вежливые и спрашивают, как вы. Именно это и пугает.":
        "The counter shows a one for the first time. Until the shift ends customers are calm, polite and ask how you are. That is the scary part.",
    "Ждать подвоха":
        "Wait for the catch",
    "😇 Подвоха нет. Это и записали как происшествие.":
        "😇 There is no catch. That was logged as an incident.",
    "📋 Задание: чистая работа":
        "📋 Task: clean work",
    "Выдать 8 заказов подряд, чтобы никто не ушёл злым. Премия 200 ₽, с разрядом больше. Прошлый рекорд — 7. Человек уже не с нами. Уволился.":
        "Hand over 8 orders in a row with nobody leaving angry. The bonus is 200 ₽, more with your grade. The record is 7. He is no longer with us. He quit.",
    "Взяться":
        "Take it on",
    "📋 Задание принято. Следим с любовью.":
        "📋 Task accepted. We are watching with love.",
    "📱 «Хорошо». С точкой. Мы запомнили.":
        "📱 “Fine.” With a full stop. We will remember.",
    "📋 Задание: цифровой детокс":
        "📋 Task: digital detox",
    "Ни разу за смену не открыть телефон. Премия 200 ₽, с разрядом больше. Задание пришло в телефон, этот раз не считается. Наверное.":
        "Do not open your phone all shift. The bonus is 200 ₽, more with your grade. The task came to your phone, that time does not count. Probably.",
    "📋 Задание: здоровая спина":
        "📋 Task: a healthy back",
    "Поднять 2 тяжёлые коробки и ни одной не уронить на себя. Премия 200 ₽, с разрядом больше. Страховка покрывает коробку.":
        "Lift 2 heavy boxes without a single failed attempt. The bonus is 200 ₽, more with your grade. The insurance covers the box.",
    "📋 Задание: железная воля":
        "📋 Task: iron will",
    "Не ходить в туалет до конца смены. Премия 300 ₽, с разрядом больше. Приложение желает удачи и уже заказало химчистку.":
        "Do not go to the toilet until the shift ends. The bonus is 300 ₽, more with your grade. The app wishes you luck and has already booked the dry cleaner.",
    "📋 Задание: искренность":
        "📋 Task: sincerity",
    "Трижды улыбнуться [R], когда у окна кто-то стоит. Премия 150 ₽, с разрядом больше. Для улыбки нужен дофамин: рилсы в телефоне [Q]. Искренность проверит нейросеть.":
        "Smile [R] three times while someone is at the window. The bonus is 150 ₽, more with your grade. Smiling needs dopamine: reels on the phone [Q]. A neural network will check your sincerity.",
    "📋 Задание: тетрис":
        "📋 Task: tetris",
    "Разложить по полкам 10 новых коробок. Премия 150 ₽, с разрядом больше. Линии не исчезают, очки не начисляются.":
        "Shelve 10 new boxes. The bonus is 150 ₽, more with your grade. Lines do not disappear and there is no score.",
    "📜 Записка Саши, 1 из 8":
        "📜 Sasha’s note, 1 of 8",
    "Если ты это читаешь, бейдж теперь у тебя. Не ешь бутерброд. Я серьёзно. Саша.":
        "If you are reading this, the badge is yours now. Do not eat the sandwich. I mean it. Sasha.",
    "Сложить в карман":
        "Pocket it",
    "📜 Поздно. Бутерброд вы ели во вторник.":
        "📜 Too late. You ate the sandwich on Tuesday.",
    "📜 Записка Саши, 2 из 8":
        "📜 Sasha’s note, 2 of 8",
    "Коплю на Питер, на один билет. Димон сказал, у него раскладушка. Раскладушка уехала раньше Димона.":
        "I am saving up for St Petersburg, one ticket. Dimon says he has a camp bed. The camp bed moved there before Dimon did.",
    "Посчитать раскладушки":
        "Count the camp beds",
    "📜 Вы тоже копите. Совпадение, решили вы.":
        "📜 You are saving up too. A coincidence, you decided.",
    "📜 Записка Саши, 3 из 8":
        "📜 Sasha’s note, 3 of 8",
    "Третье окно не открывать. Там сижу я, когда приходят спрашивать, где я.":
        "Do not open window three. That is where I sit when they come asking where I am.",
    "Помахать третьему окну":
        "Wave at window three",
    "📜 Занавеска помахала в ответ.":
        "📜 The curtain waved back.",
    "📜 Записка Саши, 4 из 8":
        "📜 Sasha’s note, 4 of 8",
    "Сегодня оштрафовали за то, что нашёл ошибку в штрафе. Ошибка была в мою пользу. Штраф нет.":
        "Today they fined me for finding a mistake in a fine. The mistake was in my favour. The fine was not.",
    "Проверить свои штрафы":
        "Check your own fines",
    "📜 Ошибок нет. За проверку штраф, но потом.":
        "📜 No mistakes. There is a fine for checking, but later.",
    "📜 Записка Саши, 5 из 8":
        "📜 Sasha’s note, 5 of 8",
    "Санёк ворует. Я сказал ему, что так нельзя. Он украл у меня эту мысль и дал совет.":
        "Sanyok steals. I told him it was wrong. He stole that thought and gave it back to me as advice.",
    "Проверить карманы":
        "Check your pockets",
    "📜 В кармане пусто и записка «от души».":
        "📜 The pocket is empty except for a note, “with love”.",
    "📜 Записка Саши, 6 из 8":
        "📜 Sasha’s note, 6 of 8",
    "Накопил 100 000. Приложение прислало торт и новую графу в договоре. Торт был в графе.":
        "I have saved 100,000. The app sent a cake and a new clause in the contract. The cake was in the clause.",
    "Перечитать договор":
        "Reread the contract",
    "📜 Договор стал длиннее, пока вы читали.":
        "📜 The contract got longer while you read it.",
    "📜 Записка Саши, 7 из 8":
        "📜 Sasha’s note, 7 of 8",
    "149 975. Завтра куплю билет. Надо только доработать смену и ни разу не улыбнуться.":
        "149,975. Tomorrow I buy the ticket. I only need to finish the shift and not smile once.",
    "Не улыбаться":
        "Do not smile",
    "📜 Осталась одна записка. Почерк торопится.":
        "📜 One note left. The handwriting is in a hurry.",
    "📜 Записка Саши, 8 из 8":
        "📜 Sasha’s note, 8 of 8",
    "Не хватило 25 ₽. Списали за улыбку: я обрадовался билету. Чемодан в холодильнике, за бухгалтерией. Билет не сгорел, он с открытой датой. Езжай за меня.":
        "I was 25 ₽ short. They fined me for smiling: I was happy about the ticket. The suitcase is in the fridge, behind accounting. The ticket is still good, the date is open. Go for me.",
    "Забрать чемодан: +2000 ₽":
        "Take the suitcase: +2000 ₽",
    "🧳 В чемодане 2000 ₽, носки и открытка: «Питер. Тут тоже есть ПВЗ».":
        "🧳 Inside: 2000 ₽, socks and a postcard: “St Petersburg. They have a pickup point here too.”",
    "Как вы сегодня? Мне правда интересно":
        "How are you today? I actually want to know",
    "Не торопитесь, я и постоять могу":
        "No rush, I like standing",
    "У вас уставший вид. Присядьте, я подожду":
        "You look tired. Sit down, I'll wait",
    "Коробка мятая? Ничего, я тоже":
        "The box is crumpled? That's all right, so am I",
    "Я вам чай принёс. Он нормальный, честно":
        "I brought you tea. It's normal tea, honest",
    "Горько! Простите, я за заказом":
        "Kiss the bride! Sorry, I'm here for a parcel",
    "Мы от невесты. Она до сих пор в очереди":
        "We're with the bride. She's still in the queue",
    "Подарок у вас в ячейке, а мы уже на свадьбе":
        "The gift is in your cell and the wedding has started",
    "Тамада сказал получить заказ на скорость":
        "The toastmaster made parcel pickup a race",
    "Плакал весь ряд стеллажей":
        "There wasn't a dry shelf in the house",
    "Ячейку помню. И твою смену в четверг помню":
        "I remember the cell. And I remember your Thursday shift",
    "Мой заказ синий, а у того мужчины развод":
        "Mine is the blue one, and that man is getting divorced",
    "Пароль у тебя слабый, внучок":
        "Your password is weak, dearie",
    "Я всё вспомнила. Лучше бы не вспоминала":
        "I remembered everything. I wish I hadn't",
    "В чате решили уходить":
        "The chat voted to leave",
    "Я с ними. Админ сказал":
        "I'm with them. Admin's orders",
    "Из солидарности, ничего личного":
        "Solidarity, nothing personal",
    "📱 Задание выполнено. Премия +{0} ₽. Приложение гордится. Собой.":
        "📱 Task done. Bonus +{0} ₽. The app is proud. Of itself.",
    "📱 Задание провалено. Приложение не злится. Оно записало.":
        "📱 Task failed. The app is not angry. It has made a note.",
    "Задание: {0} из {1}":
        "Task: {0} of {1}",
    "Задание: пока держитесь":
        "Task: holding on so far",
    "Молчание: {0}с":
        "Silence: {0}s",
    "Без сканера: ещё {0}":
        "No scanner: {0} more",
    "Записка под полками":
        "A note under the shelves",
    "🪦 Минута молчания. Не выдавать, не говорить, не вздыхать.":
        "🪦 A minute of silence. No parcels, no talking, no sighing.",
    "🪦 Вы заговорили. Кулер бы промолчал.":
        "🪦 You spoke. The cooler would have kept quiet.",
    "🪦 Дотерпели. Кулер молчал дольше всех. +0.2 ★":
        "🪦 You made it. The cooler was quiet the longest. +0.2 ★",
    "Оставили пост во время учебной тревоги":
        "Left your post during a fire drill",
    "🚶 Чат проголосовал: уходят все. Один был против, но он бот.":
        "🚶 The chat voted: everyone leaves. One was against, but he is a bot.",
    "👻 Коробки выгрузились сами. Хрупкое тоже. Виноватых нет.":
        "👻 The boxes unloaded themselves. The fragile ones too. Nobody to blame.",
    "🖤 Одна коробка дышит. Поставьте на полку, за ней придут.":
        "🖤 One box is breathing. Shelve it, someone will come for it.",
    "🪪 {0}. Штраф выписан Саше. Это вы, но платит он.":
        "🪪 {0}. The fine went to Sasha. That is you, but he pays.",
    "🤒 {0}. Штраф ушёл незнакомому человеку. Удачи ему.":
        "🤒 {0}. The fine went to a stranger. Good luck to them.",
    "🤒 Вам чужая благодарность: «{0}». +{1} ₽":
        "🤒 Someone else's thanks for you: “{0}”. +{1} ₽",
    "🪪 На бейдже «{0}». Спина уже поверила.":
        "🪪 The badge says “{0}”. Your back already believes it.",
    "Прочитать записку Саши":
        "Read Sasha's note",
    "Димон про чемодан: «Саша? Знал. Хороший был. Временный». Его билет сдали, вернули 25 ₽.":
        "Dimon on the suitcase: “Sasha? Knew him. Good guy. Temporary.” You returned his ticket and got 25 ₽ back.",

    # Интерфейс
    "ПРИНЯТО": "ACCEPTED",
    "ПОМЯТО": "DENTED",
    "ОПЯТЬ ЧЕХОЛ": "PHONE CASE. AGAIN",
    "ТИКАЕТ": "TICKING",
    "ПУСТО": "EMPTY",
    "ЧУЖОЕ": "NOT YOURS",
    "ВОЗВРАТ": "RETURN",
    "ЛУЧШЕ НЕ ЗНАТЬ": "DON'T ASK",
    "День {0}, {1} ₽. Очередь помнит вас в лицо.": "Day {0}, {1} ₽. The queue remembers your face.",
    "Начало игры": "New game",
    "Новая смена с чистого листа. Старый прогресс сгорит.": "A fresh start. Your old progress burns.",
    "Коробки → полки → розовые окна. Пока у клиентов не кончилось терпение.": "Boxes → shelves → pink windows. Before the customers lose it.",
    "Мультиплеер": "Multiplayer",
    "Настройки": "Settings",
    "Мышь, звук, графика, язык и управление.": "Mouse, sound, graphics, language and controls.",
    "Выход из игры": "Quit game",
    "На улицу. Там тоже очередь, но не к вам.": "Go outside. There is a queue there too, just not for you.",
    "🚪 Из браузера не выпустим. Закройте вкладку сами, как взрослый человек": "🚪 The browser won't let you go. Close the tab yourself, like an adult",
    "День {0}, на счету {1} ₽.": "Day {0}, {1} ₽ in the account.",
    "В главное меню": "Main menu",
    "День начнётся заново. Клиенты этого не заметят.": "The day restarts. The customers won't notice.",
    "[Q] убрать телефон": "[Q] put the phone away",
    "ПВЗ тем временем живёт своей жизнью.": "The pickup point carries on without you.",
    "[E] действие  [Q] телефон  [R] улыбка  [X] спиздить  [Esc] пауза": "[E] use  [Q] phone  [R] smile  [X] nick  [Esc] pause",
    "Терпишь {0}%": "Holding it {0}%",
    "ЛКМ": "LMB",
    "накладная": "waybill",
    "вакансия": "vacancy",
    "Груз": "Cargo",
    "Смена": "Shift",
    "На счету": "Account",
    "Рейтинг": "Rating",
    "Опыт": "Experience",
    "не нужен": "not needed",
    "Совесть": "Conscience",
    "мешает": "a hindrance",
    "Соцпакет": "Benefits",
    "пакет": "a plastic bag",
    "Карьера": "Career",
    "до стойки и обратно": "to the counter and back",
    "ПОКА НЕ УВОЛЕН": "NOT FIRED YET",
    "СРОЧНО": "URGENT",
    "[W] [A] [S] [D] ходить": "[W] [A] [S] [D] walk",
    "[Shift] бег": "[Shift] run",
    "[Пробел] прыжок": "[Space] jump",
    "[E] действие": "[E] use",
    "[Q] телефон": "[Q] phone",
    "[R] улыбка": "[R] smile",
    "[X] спиздить заказ": "[X] nick a parcel",
    "[1] – [4] ответы": "[1] – [4] answers",
    "[Esc] пауза": "[Esc] pause",
    "[ЛКМ] луч MONDEO, если повезло": "[LMB] MONDEO beam, if you got lucky",
    "настройки": "settings",
    "Графика": "Graphics",
    "Быстро": "Fast",
    "Красиво": "Pretty",
    "управление": "controls",

    # Лужи и швабра
    "Вытереть лужу (держи)": "Mop up the puddle (hold)",
    "Вытереть лужу ногой (держи долго)": "Wipe the puddle with your foot (hold, a lot)",
    "Взять швабру": "Take the mop",
    "Поставить швабру": "Put the mop back",
    "🧹 Швабра вернулась в ведро сама. Единственная, кто тут без опозданий.": "🧹 The mop walked back to its bucket. The only one here who is never late.",
    "💫 Вы упали на хрупкое. Оно смягчило.": "💫 You landed on something fragile. It softened the fall.",
    "💫 Бегать по мокрому нельзя. Инструкция тоже мокрая.": "💫 No running on wet floors. The instructions are wet too.",
    "Скользко у вас. Прям как в карьере": "Slippery here. Just like my career",
    "Я полежу. Тут очередь быстрее идёт": "I'll stay down. The queue moves faster here",
    "Отзыв напишу лёжа. Всё равно тут": "I'll write the review lying down. I'm here anyway",
    "Пол поставил мне одну звезду": "The floor gave me one star",
    "Не поднимайте, я впервые за год отдыхаю": "Don't help me up, it's my first rest this year",
    "Табличку бы. Хотя кто их читает": "A sign would help. Not that anyone reads them",

    # ---------- Шутки, 29.12.2026 ----------
    "Двести саморезов и рулетка. Для себя": "Two hundred screws and a tape measure. For me",
    "Лопата, мешки и «Хвоя». На дачу": "Shovel, bags, pine freshener. For the garden",
    "Я за заказом. И немного за вниманием": "Here for my order. And some attention",
    "Мне сказали, вы ещё живы. Решил проверить": "I heard you were still alive. Came to check",
    "Батарейки. В пульт. Больше радости нет": "Batteries. For the remote. My last joy",
    "Скелет учебный, в разборе. Это мне": "One study skeleton, unassembled. Mine",
    "Я три дня смотрел, как он «в пути»": "I watched it be “in transit” for three days",
    "Открытку жене. Срок хранения вчера вышел": "A card for my wife. Storage expired yesterday",
    "Код пришёл бывшей. Звоните ей сами": "My ex got the code. You call her",
    "Мой код — ваша совесть. Не подошёл?": "My code is your conscience. Not valid?",
    "Код был на руке. Я помыл руки. Зря": "It was on my hand. I washed it. Big mistake",
    "Давайте я угадаю код, а вы моргнёте": "I'll guess the code and you blink",
    "Назову код, если назовёте свою зарплату": "I'll swap you the code for your salary figure",
    "Позовите старшего! Как это «умер»?": "Get me the manager! What do you mean, “dead”?",
    "Я быстрее бы сам это сшил!": "I could have sewn it faster myself!",
    "За это время гарантия кончилась!": "My warranty ran out in this queue!",
    "Я тут состарился! Верните меня как было!": "I grew old here! Restore me as I was!",
    "Удаляю приложение! Как только найду где": "Deleting the app! Once I find out how",
    "Свет выключите. И зеркало тоже": "Turn off the light. And the mirror",
    "Кто-то уже ходил в этом. Долго": "Someone has worn this before. For years",
    "Если не выйду, скажите жене, что мало": "If I never come out, tell my wife it was tight",
    "Не подошло. По гороскопу": "Didn't fit. Horoscope-wise",
    "Возврат. Причина: увидел себя": "Return. Reason: saw myself",
    "Пятно было. Просто не моё": "The stain was there. It's just not mine",
    "Вы лучший! Уволят — пишите": "You are the best! Text me when they fire you",
    "Целое! Я уже и заявление написал": "It's intact! And I already filed a complaint",
    "Чаевых нет, но я вам кивнул": "No tip, but I did nod",
    "Быстро! Прям неудобно, что ругался": "That was quick! Now I regret the yelling",
    "Я не покупать, я греться. И купить": "I only came to get warm. And to buy",
    "Платье на выход. Выход пока отложила": "A dress for my last outing. Outing postponed",
    "Тут раньше гробы были. Вежливее были": "They sold coffins here once. Politer people",
    "Оно ещё пахнет… или это я…": "It has a smell… or that might be me…",
    "Да ты знаешь! Как у Зинки, только целое…": "You know the one! Like Zina has, but not broken…",
    "На букву… букву тоже забыла…": "Starts with a… forgot the letter too…",
    "Себе оставь. Наследство будет": "Keep it then. Call it your inheritance",
    "Саша бы угадал. Он и мёртвый угадывал": "Sasha would have guessed. Even dead, he did",
    "Кредит одобрили! Всё несите!": "My loan got approved! Bring everything!",
    "Я в завязке. Это последние восемь": "I quit shopping. These are my last eight",
    "Засекайте! Рекорд — сорок минут": "Start the timer! My record is forty minutes",
    "Я просто хотела их подержать. Все": "I only wanted to hold them. All of them",
    "Возврат. А коробочки красивые оставлю": "Return it all. I'll keep the pretty boxes",
    "Я не опоздала. У меня просто утро": "I'm not late. It's just my morning",
    "Два пакета. Один мне, один телефону": "Two bags. One for me, one for my phone",
    "Мне такие даже не нравятся. Совсем": "I don't even like girls like that. At all",
    "Я женат. Почти. На работе": "I'm married. Almost. To my job",
    "Девушка, я швабру умею держать!": "Miss, I know how to hold a mop!",
    "Заберите мой заказ. Он вам нужнее": "Take my order. You need it more",
    "И мы такие были. Я, например": "We had girls like that too. Me, for one",
    "Девочка мёрзнет! Дайте ей котлету": "The girl is freezing! Give her a meatball",
    "Клёш! У меня такой в шкафу с 74-го": "Flares! Mine have hung in the closet since '74",
    "Я в порядке. А вот гордость — вызывайте": "I'm fine. My pride needs an ambulance",
    "Блять, что у вас здесь происходит": "What the hell kind of place is this",
    "Кто пол помыл?! А, никто": "Who mopped this floor?! Oh. Nobody",
    "Похудел. Чем вы его тут кормили?": "He lost weight. What did you feed him?",
    "«Криптовалюта — воздух. А чехол можно потрогать»": "“Crypto is air. A phone case you can touch”",
    "«Диверсификация: часть чехлов под матрасом»": "“Diversify: keep some cases under the mattress”",
    "Отгул по случаю утраты одобрен: 7 минут. Уложитесь вместе с дорогой": "Your bereavement leave is approved: 7 minutes. Travel included",
    "Сегодня день психического здоровья. Поздравляем и отменяем обед": "Today is Mental Health Day. Congratulations, lunch is cancelled",
    "Коллега не выходит на связь третий день. Поставьте ему оценку": "A colleague has been silent for three days. Please rate them",
    "Вы работаете с нас уже 1000 часов! Опечатки нет": "You have worked off us for 1000 hours! That's not a typo",
    "Сотруднику месяца — бесплатный гроб. Самовывоз, хранение 5 дней": "Employee of the month wins a free coffin. Pick-up only, held for 5 days",
    "Клиент оставил вам чаевые. Мы нашли им применение": "A customer left you a tip. We found a use for it",
    "Вам звонили из 20 организаций. Мы сказали, что вы на месте": "20 agencies called for you. We told them where you are",
    "Вы в топ-3 самых живых сотрудников региона": "You are among the top 3 most alive employees in the region",
    "Мы заметили, что вы вздохнули. Это засчитано как перерыв": "We noticed you sighed. It's been logged as a break",
    "Ваш отпуск одобрен. Он прошёл в марте, пока вы работали": "Your holiday was approved. It took place in March while you worked",
    "Опрос: вам нравится работа? Ответ «да» уже отправлен": "Survey: do you like your job? Your answer “yes” has been sent",
    "Напоминаем: вы не сотрудник, вы партнёр. Партнёрам обед не положен": "Reminder: you are a partner, not an employee. Partners get no lunch",
    "Обновили условия. Согласие получено: вы открыли глаза": "Terms updated. Consent received: you opened your eyes",
    "Акция: приведи друга и поделись с ним своей ставкой": "Offer: bring a friend and share your wage with them",
    "Саша просил передать, что график он видел. Саша, перестаньте": "Sasha says he has seen the schedule. Sasha, please stop",
    "Кнопку «Уволиться» перенесли. Куда — не скажем": "We moved the “Quit” button. We'll not say where",
    "Я тут временно": "I'm only here temporarily",
    "Спина не болит. Она просто больше не отвечает": "My back doesn't hurt. It just stopped answering",
    "Я не устал. Я в энергосберегающем режиме, как батарея дома": "I'm not tired. I'm saving energy, like the radiator at home",
    "В Питере дождь триста дней. Зато не видно, что плачу": "In St Petersburg it rains 300 days a year. Nobody can tell I'm crying",
    "Холодильник стоит 0,3 Питера. Обед — 0,001. Не обедаю": "A fridge costs 0.3 of a St Petersburg. Lunch is 0.001. I skip lunch",
    "Бутерброд в чемодане зашевелился. Значит, дозрел": "The sandwich in my suitcase moved. It must be ripe",
    "Я вас услышала. Не услышала": "I hear you. I didn't hear you",
    "Оставайтесь на линии. Предыдущий оставался до конца": "Please hold the line. The last one held it to the end",
    "Ваше мнение важно. Храним его там, где никто не найдёт": "Your opinion matters. We keep it where nobody will find it",
    "Я улыбаюсь не вам. Лицо так застыло в 2023-м": "I'm not smiling at you. My face froze like this in 2023",
    "Могу ещё чем-то не помочь?": "Is there anything else I can't help you with?",
    "Салон, где все молчат. Даже фен. Особенно фен": "A salon where everyone is silent. Even the hairdryer. Above all the hairdryer",
    "День в карете, два пешком": "One day in a carriage, two on foot",
    "Я вас умоляю, это не вскрыто. Это проветривается": "I beg you, it's not opened. It's airing out",
    "Не делайте мне нервы, их уже описали приставы": "Leave my nerves alone, the bailiffs have already seized them",
    "Это не долг, это инвестиция с отрицательным ростом": "It's not debt, it's an investment with negative growth",
    "Коллектор звонил. Голос грустный. Я накормил его советом": "A debt collector called. Sad voice. I fed him some advice",
    "Коробка вскрыта? Это она от радости": "The box is open? It burst with joy",
    "Пакет откройте. Приём": "Open the bag. Over",
    "Я всё видела. Половину": "I saw everything. Half of it",
    "Клиент потеет. Либо украл, либо живой. Второе проверим": "The customer is sweating. Either a thief or alive. We'll check the latter",
    "Интуиция не подводила ни разу. Кроме директора, бывшего и крыши": "My intuition never failed me. Except the director, my ex and the roof",
    "Я не злая. Лицо выдали вместе с дубинкой. Дубинку сдала": "I'm not angry. The face came with the baton. I returned the baton",
    "Рация, доложите обстановку. Молчит. Значит, спокойно": "Radio, report. Silence. All quiet, then",
    "Слишком живо реагировали на зарплату": "Reacted too vividly to the salary",
    "Сердцебиение громче фоновой музыки": "Heartbeat louder than the background music",
    "Похоронили надежду в рабочее время": "Buried your hopes during working hours",
    "Отбросили тень на репутацию компании": "Cast a shadow on the company's reputation",
    "Умерли от смеха без согласования": "Died of laughter without approval",
    "Подумали об увольнении. Мы видели": "Thought about quitting. We saw it",
    "Зевнули на камеру. Камера тоже захотела спать": "Yawned at the camera. Now the camera is sleepy",
    "Сказали «здравствуйте» человеку, который был не в духе": "Said “hello” to someone in a bad mood",
    "Тень обедала дольше вас": "Your shadow took a longer lunch than you",
    "Скотч кончился в вашу смену": "The tape ran out on your shift",
    "Место на кладбище с видом на ПВЗ. Рассрочка 0%": "A burial plot with a view of the pick-up point. 0% instalments",
    "Обед в холодильнике подписан. Подпись не ваша": "The lunch in the fridge has a name on it. Not yours",
    "Кот отработал смену лучше всех. Просто лежал": "The cat had the best shift of all. It just lay there",
    "Камера №4 подписалась на вас": "Camera 4 is now following you",
    "Расчётный лист: оклад, премия, шутка. Первые два — шутка": "Payslip: salary, bonus, joke. The first two are the joke",
    "Дофамин закончился. Есть аналог: грусть": "Out of dopamine. We have a substitute: sadness",
    "Посылка едет дольше, чем вы живёте в этом городе": "The parcel has travelled longer than you have lived here",
    "Тайный покупатель купил. Тайно. Никто не выдал": "The mystery shopper bought something. Mysteriously. Nobody handed it over",
    "День рождения на смене. Торт в возвратах": "A birthday on shift. The cake is among the returns",
    "20 микрозаймов — это уже один макрозайм": "20 payday loans add up to one pay-year loan",
    "Стул уволился. Сказал, что на него давят": "The chair quit. Said it was under pressure",
    "Улыбка по брендбуку: 8 зубов. Остальные сдать на склад": "Brand book smile: 8 teeth. Return the rest to the warehouse",
    "Швабра — единственный коллега, который держится": "The mop is the only colleague still standing",
    "Выходной перенесли. На прошлую жизнь": "Your day off was moved. To a previous life",
    "Рулетка строительная": "Tape measure",
    "мерить… соседа… то есть забор…": "to measure… my neighbour… the fence, I mean…",
    "Освежитель «Хвоя»": "Pine air freshener",
    "чтоб в туалете, как в лесу…": "so the toilet feels like a forest…",
    "Батарейки, 40 шт.": "Batteries, 40 pcs",
    "маленькие… в пульт… и внутрь деду…": "little ones… for the remote… and for grandpa…",
    "Лупа с подсветкой": "Magnifying glass with a light",
    "читать, что мелким… в кредите…": "to read the small print… in my loan…",
    "Капкан на крота": "Mole trap",
    "ходит по огороду… без спросу… хвать!..": "he walks in my garden… uninvited… snap!..",
    "Тапки, 43-й размер": "Slippers, size 43",
    "на ноги… деду… он их ещё не видел…": "for the feet… grandpa has not seen them yet…",
    "Санёк измеряет свой шкафчик рулеткой, потом коробку. Улыбается.": "Sanyok measures his locker with a tape, then a box. He smiles.",
    "Санёк машет камере левой рукой. Правая уходит с товаром.": "Sanyok waves to the camera with his left hand. His right one leaves with the goods.",
    "Санёк выносит мусор. Мусор пищит на рамке.": "Sanyok takes out the trash. The trash beeps at the gate.",
    "Кадр не найден. Кадр просит не беспокоить.": "Frame not found. The frame asks not to be disturbed.",
    "Вы смотрите в камеру, где вы смотрите в камеру.": "You are watching a camera where you are watching a camera.",
    "Швабра падает сама. Объяснительную писать вам.": "The mop falls over by itself. You will write the report.",
    "Фикус повернулся к окну. Все хотят уволиться.": "The ficus turned to the window. Everyone wants to quit.",
    "Обед. На кадре никого. На обеде тоже.": "Lunch break. Nobody in the frame. Nobody at lunch either.",
    "📱 GAZON: «{0}»": "📱 GAZON: “{0}”",
    "{0}: «{1}»": "{0}: “{1}”",
    # Мультиплеер
    "Страдать вчетвером. Деньги общие, виноваты все.": "Suffering for four. Shared money, shared blame.",
    "проба": "beta",
    "📦 В браузер напарники не помещаются. Мультиплеер — в версии для компьютера": "📦 Partners do not fit in a browser. Multiplayer is in the PC version",
    "Пауза только у тебя. Напарники и очередь продолжают.": "Only you are paused. Your partners and the queue carry on.",
    "Смена закроется у всех. Напарники запомнят.": "The shift closes for everyone. Your partners will remember.",
    "Напарники доработают без тебя. И обсудят.": "Your partners will finish without you. And talk about it.",
    "мультиплеер": "multiplayer",
    "До четырёх человек, деньги и рейтинг общие, увольняют тоже всех. Один создаёт смену, остальные подключаются по коду.": "Up to four people, shared money and rating, and everyone gets fired together. One creates the shift, the rest join by code.",
    "🙅 Сначала решим с прошлой покупкой. Касса одна, совесть общая": "🙅 Settle the last purchase first. One register, one shared conscience",
    "Зал один на всех: кто первый взял коробку, тот и несёт. Чем больше вас, тем больше клиентов. Начальство считает, что это справедливо.": "One hall for everyone: whoever grabs a box first carries it. The more of you, the more customers. Management considers this fair.",
    "Создать смену": "Create a shift",
    "Подключиться": "Join",
    "подключиться": "join",
    "Код из шести цифр — на экране у того, кто создал смену. Если вы в одной сети, подойдёт и адрес.": "The six-digit code is on the screen of whoever created the shift. On the same network, the address works too.",
    "стучимся…": "knocking…",
    "Ищем смену. Обычно отвечают сразу.": "Looking for the shift. They usually answer at once.",
    "Отмена": "Cancel",
    "Код для напарников: {0}": "Code for your partners: {0}",
    "Кода нет: сервер встреч не отвечает. Пробуем ещё": "No code: the meeting server is not answering. Still trying",
    "Получаем код…": "Getting a code…",
    "Скопировать код": "Copy the code",
    "Напарник может зайти и посреди смены.": "A partner can join in the middle of a shift too.",
    "В одной сети можно и по адресу: {0}": "On the same network, the address works too: {0}",

    "Ты в деле. Смену начнёт тот, кто её создал.": "You are in. Whoever created the shift will start it.",
    "[{0}] {1} — это ты": "[{0}] {1} — that's you",
    "[{0}] {1} — напарник": "[{0}] {1} — partner",
    "[{0}] {1} — свободно": "[{0}] {1} — free",
    "Продолжить: день {0}, {1} ₽": "Continue: day {0}, {1} ₽",
    "Начать заново": "Start over",
    "Начать смену": "Start the shift",
    "Выйти": "Leave",
    "🚪 Порт {0} занят. Закройте вторую копию игры, если она уже ждёт напарников": "🚪 Port {0} is taken. Close the other copy of the game if it is already waiting for partners",
    "📪 Нужен код из шести цифр или адрес вроде 192.168.0.10": "📪 It takes a six-digit code or an address like 192.168.0.10",
    "📪 Смены с таким кодом нет. Код меняется каждый раз, спросите свежий": "📪 There is no shift with this code. It changes every time, ask for a fresh one",
    "📪 Сервер встреч не отвечает. В одной сети можно по адресу": "📪 The meeting server is not answering. On the same network, use the address",
    "📪 Хост не открывает. Наверное, с клиентом. Попробуйте ещё раз": "📪 The host is not answering. Probably with a customer. Try again",
    "🚪 {0} больше не на смене. Заявления не оставлено": "🚪 {0} is no longer on shift. No resignation letter was left",
    "📪 По этому адресу не открывают. Смена создана? Сеть общая? Брандмауэр разрешил?": "📪 Nobody answers at this address. Is the shift created? Same network? Firewall allows it?",
    "🚪 Связь со сменой пропала. Вы свободны, но без справки": "🚪 Lost contact with the shift. You are free to go, but without a certificate",
    "🪪 {0} выходит на смену. Стажировка — сразу": "🪪 {0} is on shift. Training: none",
    "🚪 Смена укомплектована: четверо. Пятый — это уже очередь": "🚪 The shift is full: four people. A fifth one is a queue",
    "🚪 У напарника другая версия игры. Обновитесь оба": "🚪 Your partner has a different version of the game. Update both",
    "🪙 Голоса поровну. Монетка решила за вас, как и всегда": "🪙 A tie. The coin decided for you, as always",
    "🙅 Коллектив против: {0}": "🙅 The team says no: {0}",
    "💸 Пока голосовали, денег не осталось. Демократия": "💸 The money ran out while you were voting. Democracy",
    "Точка ПВЗ ирл": "Pickup point IRL",
    "Решаем вместе: как большинство, так и будет.": "We decide together: the majority wins.",
    "Проголосовали {0} из {1}. Ждём ещё {2} с": "Voted: {0} of {1}. {2} s left",
    "{0} просит: {1}, {2} ₽": "{0} wants: {1}, {2} ₽",
    "{0}. Ждём остальных, {1} с": "{0}. Waiting for the others, {1} s",
    "{0} [Y] за [N] против, {1} с": "{0} [Y] yes [N] no, {1} s",

    # Мультиплеер, шаг 4
    "Займи до зарплаты.": "Lend me some till payday.",
    "Данил, у нас зарплата в один день.": "Danil, we get paid on the same day.",
    "Таки да, но у меня она уже кончилась.": "True, but mine has already run out.",
    "Лёха, шо ты прячешь в телефоне?": "Lyokha, what are you hiding in that phone?",
    "Билет в Питер.": "A ticket to St. Petersburg.",
    "Возвратный? Я знаю, кому сдать.": "Refundable? I know a guy.",
    "Ты мне должен две тысячи.": "You owe me two thousand.",
    "Я тебя умоляю, встань в очередь.": "I beg you, get in line.",
    "В какую?": "What line?",
    "Ты двадцать первый. Сразу за банком.": "You are number twenty-one. Right behind the bank.",
    "Диан, я уеду, скучать будешь?": "Diana, when I leave, will you miss me?",
    "Ваше обращение зарегистрировано. Срок рассмотрения три года.": "Your request has been registered. Processing time: three years.",
    "Ты опять не спал?": "You didn't sleep again?",
    "Димон голосовое прислал. Восемь минут.": "Dimon sent a voice message. Eight minutes.",
    "О чём?": "What about?",
    "Чайки.": "Seagulls.",
    "Как думаешь, в Питере есть ПВЗ?": "Think they have pickup points in St. Petersburg?",
    "Есть. Я звонила. Там тоже никто не берёт трубку.": "They do. I called. Nobody picks up there either.",
    "Что в чемодане?": "What's in the suitcase?",
    "Мечта.": "A dream.",
    "Откройте мечту.": "Open the dream.",
    "Где был с двух до трёх?": "Where were you between two and three?",
    "На приёмке.": "In receiving.",
    "Свидетели?": "Witnesses?",
    "Сорок коробок.": "Forty boxes.",
    "Допрошу каждую.": "I'll question every one.",
    "Марин, а у тебя мечта есть?": "Marina, do you have a dream?",
    "Есть. Чтобы все вышли с поднятыми руками.": "I do. Everyone comes out with their hands up.",
    "А потом?": "And then?",
    "А потом чай.": "And then tea.",
    "Вам звонил банк.": "Your bank called.",
    "И шо ты сказала?": "And what did you say?",
    "Что вы умерли.": "That you had died.",
    "Умница.": "Clever girl.",
    "Они прислали венок и график платежей.": "They sent a wreath and a payment schedule.",
    "Диана, скажи коллекторам, шо меня нет.": "Diana, tell the collectors I'm gone.",
    "Сказала. Они уточнили, насколько.": "I did. They asked how gone.",
    "И шо?": "And?",
    "Предложили рассрочку.": "They offered installments.",
    "Клиент спрашивает, почему коробка такая лёгкая.": "A customer asks why the box is so light.",
    "Скажи, облегчённая версия.": "Say it's the lite version.",
    "Он за неё доплатил.": "He paid extra for it.",
    "Видишь, все довольны.": "See, everyone's happy.",
    "Улыбнись клиенту.": "Smile at the customer.",
    "Я улыбалась. Он вызвал полицию.": "I did. He called the police.",
    "Я её тоже досмотрела.": "I searched them too.",
    "Кто звонил?": "Who called?",
    "Ошиблись номером.": "Wrong number.",
    "Сорок минут?": "For forty minutes?",
    "Им тоже было одиноко.": "They were lonely too.",
    "Оцените охрану от одного до пяти.": "Rate our security from one to five.",
    "Кто спрашивает?": "Who's asking?",
    "Принято. Единица за дружелюбие.": "Noted. One for friendliness.",
    "Карманы.": "Pockets.",
    "Шо карманы?": "What about them?",
    "Шуршат.": "They rustle.",
    "Это у меня душа шуршит.": "That's my soul rustling.",
    "Душа в чехле от Poco?": "A soul in a Poco case?",
    "День в карете, два пешком.": "One day in a carriage, two on foot.",
    "Мариночка, вы сегодня прекрасны.": "Marina, darling, you look wonderful today.",
    "Что украл?": "What did you steal?",
    "Почему сразу украл?": "Why would I steal anything?",
    "В прошлый раз я была «очаровательна», и пропал сканер.": "Last time I was \"charming\", and a scanner went missing.",
    "Я нашла пустую коробку.": "I found an empty box.",
    "Поздравляю, воздух нынче дорогой.": "Congratulations, air is expensive these days.",
    "На ней твои отпечатки.": "It has your fingerprints on it.",
    "Это автограф.": "That's an autograph.",
    "Все живы?": "Everyone alive?",
    "Определите «живы».": "Define \"alive\".",
    "Таки да.": "So to speak, yes.",
    "Приём.": "Over.",
    "Занято. {0} думает": "Occupied. {0} is thinking",
    "Швабра занята: {0}": "Mop taken: {0}",
    "🧹 Потянули вдвоём. Швабра выбрала: {0}": "🧹 You both grabbed it. The mop chose: {0}",
    "🚽 Сели вдвоём. Уступили по старшинству: {0}": "🚽 You both sat down. Seniority wins: {0}",
}
