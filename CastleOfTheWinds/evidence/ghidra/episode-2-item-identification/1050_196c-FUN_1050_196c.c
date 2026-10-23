// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:196c; signature and types are provisional.
// Calls: []
// Callers: [FUN_10c8_0ed2, FUN_1050_1538, FUN_10d0_0eda, FUN_1018_02de, FUN_1060_0808, FUN_1050_0caa, FUN_1050_1362, FUN_1058_2a6e, FUN_1050_1bee, FUN_1018_071e, FUN_1090_1308]

byte __stdcall16far FUN_1050_196c(uint param_1,char *param_2)

{
  char cVar1;
  byte bVar2;
  undefined1 *puVar3;
  
  bVar2 = param_2[1];
  if ((param_1 & 1) != 0) {
    param_2[9] = param_2[9] | 1;
  }
  cVar1 = *param_2;
  if (cVar1 == '\x01') {
    puVar3 = (undefined1 *)&DAT_10d8_3d7c;
  }
  else if (cVar1 == '\x02') {
    puVar3 = (undefined1 *)&DAT_10d8_3d8c;
  }
  else if (cVar1 == '\x03') {
    puVar3 = (undefined1 *)&DAT_10d8_41f2;
  }
  else {
    if (cVar1 != '\x04') {
      return 0;
    }
    puVar3 = (undefined1 *)&DAT_10d8_3d91;
  }
  if ((param_1 & 2) == 0) {
    bVar2 = puVar3[bVar2 >> 3] & (byte)(1 << (bVar2 & 7));
  }
  else {
    puVar3[bVar2 >> 3] = puVar3[bVar2 >> 3] | '\x01' << (bVar2 & 7);
    bVar2 = 1;
  }
  return bVar2;
}


