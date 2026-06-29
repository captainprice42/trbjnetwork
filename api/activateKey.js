const admin = require("firebase-admin");

// Firebase Admin SDK'yı başlatıyoruz.
// ÖNEMLİ: Anahtar bilgisi Vercel'in "Environment Variables" bölümünden güvenli bir şekilde okunacak.
if (!admin.apps.length) {
  try {
    admin.initializeApp({
      credential: admin.credential.cert(JSON.parse(process.env.FIREBASE_SERVICE_ACCOUNT_KEY))
    });
  } catch (e) {
    console.error("Firebase Admin SDK başlatılamadı:", e);
  }
}

const db = admin.firestore();

// Vercel bu fonksiyonu otomatik olarak bir URL'ye dönüştürecek.
module.exports = async (req, res) => {
  // Sadece POST isteklerini kabul et
  if (req.method !== 'POST') {
    return res.status(405).json({ success: false, message: 'Method Not Allowed' });
  }

  const { key, hwid } = req.body;

  if (!key || !hwid) {
    return res.status(400).json({ success: false, message: "İstek, 'key' ve 'hwid' alanlarını içermelidir." });
  }

  try {
    const keyRef = db.collection("keys").doc(key);
    const keyDoc = await keyRef.get();

    if (!keyDoc.exists) {
      return res.status(404).json({ success: false, message: "Geçersiz veya bulunamayan aktivasyon anahtarı." });
    }

    const keyData = keyDoc.data();
    const boundHwid = keyData.boundHwid;

    if (!boundHwid) {
      await keyRef.update({ boundHwid: hwid });
    } else if (boundHwid !== hwid) {
      return res.status(403).json({ success: false, message: "Bu anahtar başka bir cihaza kilitlenmiştir." });
    }

    const modIds = keyData.modIds;
    if (!modIds || modIds.length === 0) {
      return res.status(200).json({ success: true, message: "Anahtar aktif, ancak atanmış mod bulunmuyor.", mods: [] });
    }

    const modsPromises = modIds.map((id) => db.collection("mods").doc(id).get());
    const modsSnapshots = await Promise.all(modsPromises);

    const mods = modsSnapshots
      .filter((doc) => doc.exists)
      .map((doc) => ({ id: doc.id, ...doc.data() }));

    return res.status(200).json({ success: true, message: "Anahtar başarıyla etkinleştirildi!", mods: mods });

  } catch (error) {
    console.error("Sunucu hatası:", error);
    return res.status(500).json({ success: false, message: "Sunucuda beklenmedik bir hata oluştu." });
  }
};
