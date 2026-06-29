const functions = require("firebase-functions");
const admin = require("firebase-admin");

admin.initializeApp();
const db = admin.firestore();

/**
 * Bir aktivasyon anahtarını doğrular, HWID'ye bağlar ve ilişkili modları döndürür.
 * @param {object} data - İstemciden gelen veri.
 * @param {string} data.key - Etkinleştirilecek aktivasyon anahtarı.
 * @param {string} data.hwid - İstemci cihazının donanım kimliği.
 * @returns {Promise<object>} Başarılı olursa mod listesini, başarısız olursa hata mesajını içeren bir nesne.
 */
exports.activateKey = functions.https.onCall(async (data, context) => {
  const key = data.key;
  const hwid = data.hwid;

  if (!key || !hwid) {
    throw new functions.https.HttpsError(
        "invalid-argument",
        "İstek, 'key' ve 'hwid' alanlarını içermelidir.",
    );
  }

  const keyRef = db.collection("keys").doc(key);
  const keyDoc = await keyRef.get();

  if (!keyDoc.exists) {
    throw new functions.https.HttpsError(
        "not-found",
        "Geçersiz veya bulunamayan aktivasyon anahtarı.",
    );
  }

  const keyData = keyDoc.data();
  const boundHwid = keyData.boundHwid;

  // 1. Key daha önce kullanılmamışsa, HWID'yi bağla.
  if (!boundHwid) {
    await keyRef.update({boundHwid: hwid});
    functions.logger.log(`Anahtar '${key}' HWID '${hwid}' ile bağlandı.`);
  } else if (boundHwid !== hwid) {
    // 2. Key kullanılmışsa ve HWID eşleşmiyorsa, reddet.
    throw new functions.https.HttpsError(
        "permission-denied",
        "Bu anahtar başka bir cihaza kilitlenmiştir.",
    );
  }

  // 3. Key geçerliyse, modları getir.
  const modIds = keyData.modIds;
  if (!modIds || modIds.length === 0) {
    return {
      success: true,
      message: "Anahtar aktif, ancak atanmış mod bulunmuyor.",
      mods: [],
    };
  }

  const modsPromises = modIds.map((id) => db.collection("mods").doc(id).get());
  const modsSnapshots = await Promise.all(modsPromises);

  const mods = modsSnapshots
      .filter((doc) => doc.exists)
      .map((doc) => ({
        id: doc.id,
        ...doc.data(),
      }));

  return {
    success: true,
    message: "Anahtar başarıyla etkinleştirildi!",
    mods: mods,
  };
});
