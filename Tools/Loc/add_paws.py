import json
# the Helping Paws badge can be tapped: this line says what the paws do
NEW = ["Helping Paws tidy a mess or unfold the blanket, one paw each. Tap a tidied spot or a fold tab to get it back."]
T = {
'es': ["Las Patitas de ayuda ordenan un desorden o despliegan la manta, una patita cada vez. Toca un sitio ordenado o una pestaña para recuperarla."],
'pt': ["As Patinhas de ajuda arrumam uma bagunça ou desdobram a manta, uma patinha de cada vez. Toque em um lugar arrumado ou em uma aba para recuperá-la."],
'fr': ["Les Coups de patte rangent un désordre ou déplient la couverture, un à la fois. Touchez un endroit rangé ou un rabat pour le récupérer."],
'de': ["Helfende Pfoten räumen Unordnung auf oder falten die Decke auf, je eine Pfote. Tippe auf eine aufgeräumte Stelle oder eine Klappe, um sie zurückzuholen."],
'it': ["Le Zampe d'aiuto riordinano un pasticcio o aprono la coperta, una zampa alla volta. Tocca un punto riordinato o un lembo per riprenderla."],
'id': ["Cakar Bantuan merapikan kekacauan atau membuka lipatan selimut, satu cakar setiap kali. Ketuk tempat yang sudah dirapikan atau lipatan untuk mengambilnya kembali."],
'ms': ["Tapak Bantuan mengemas sepah atau membuka lipatan selimut, satu tapak setiap kali. Ketik tempat yang dikemas atau lipatan untuk mengambilnya semula."],
'tr': ["Yardım Patileri bir dağınıklığı toplar ya da battaniyeyi açar, her seferinde bir pati. Geri almak için toplanmış bir yere ya da bir kıvrıma dokun."],
'pl': ["Pomocne Łapki sprzątają bałagan albo rozkładają kocyk, po jednej łapce. Dotknij posprzątanego miejsca lub zakładki, aby ją odzyskać."],
'ru': ["Лапки помощи убирают беспорядок или разворачивают одеяло, по одной лапке. Нажмите на убранное место или отворот, чтобы вернуть её."],
'vi': ["Chân Giúp Đỡ dọn chỗ bừa bộn hoặc mở chăn ra, mỗi lần một cái. Chạm vào chỗ đã dọn hoặc nếp gấp để lấy lại."],
'zh-Hans': ["帮手爪可以收拾杂物或打开被子，每次用一个。点一下已整理的地方或折角可以收回。"],
'zh-Hant': ["幫手爪可以收拾雜物或打開被子，每次用一個。點一下已整理的地方或摺角可以收回。"],
'ja': ["おたすけの手で、散らかったものを片づけたり、ふとんを広げたりできます（1回に1つ）。片づけた場所か折り返しをタップすると戻せます。"],
'ko': ["도움의 발로 어질러진 것을 정리하거나 이불을 펼 수 있어요. 한 번에 하나씩 들어요. 정리한 곳이나 접힌 부분을 눌러 되찾으세요."],
'ar': ["مخالب المساعدة ترتّب الفوضى أو تفتح البطانية، مخلب واحد في كل مرة. اضغط على مكان مرتّب أو طيّة لتستعيده."],
'ur': ["مددگار پنجے بکھری چیز صاف کرتے ہیں یا رضائی کھولتے ہیں، ہر بار ایک پنجہ۔ واپس لینے کے لیے صاف کی ہوئی جگہ یا تہہ کو دبائیں۔"],
'hi': ["मददगार पंजे बिखरी चीज़ साफ़ करते हैं या रज़ाई खोलते हैं, हर बार एक पंजा। वापस लेने के लिए साफ़ की गई जगह या मोड़ पर टैप करें।"],
'bn': ["সাহায্যের থাবা দিয়ে এলোমেলো জিনিস গোছানো যায় বা কাঁথা খোলা যায়, প্রতিবার একটি থাবা। ফিরে পেতে গোছানো জায়গায় বা ভাঁজে ট্যাপ করুন।"],
'th': ["อุ้งเท้าช่วยเหลือใช้เก็บของที่รกหรือคลี่ผ้าห่ม ครั้งละหนึ่งอัน แตะจุดที่เก็บแล้วหรือส่วนที่พับเพื่อเอาคืน"],
}
keys = json.load(open('keys.json', encoding='utf-8'))
if NEW[0] not in keys:
    for c, lines in T.items():
        assert len(lines) == len(NEW), c
        old = open('tr_%s.txt' % c, encoding='utf-8').read().split('\n')
        if old[-1] == '': old = old[:-1]
        assert len(old) == len(keys), (c, len(old))
        open('tr_%s.txt' % c, 'w', encoding='utf-8').write('\n'.join(old + lines) + '\n')
    json.dump(keys + NEW, open('keys.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
print(len(json.load(open('keys.json', encoding='utf-8'))))
