// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:1956; signature and types are provisional.
// Calls: []
// Callers: [FUN_1020_0ed0, FUN_1030_0708, FUN_1030_02c8, FUN_1068_0cac, FUN_1068_134c, FUN_1068_1bd8, FUN_1070_2a9c, FUN_1068_1522, FUN_10a8_1308, FUN_1078_0808, FUN_1028_0f00]

byte __stdcall16far FUN_1068_1956(uint param_1,char *param_2)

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
    puVar3 = (undefined1 *)&DAT_10f8_3d6c;
  }
  else if (cVar1 == '\x02') {
    puVar3 = (undefined1 *)&DAT_10f8_3d7c;
  }
  else if (cVar1 == '\x03') {
    puVar3 = (undefined1 *)&DAT_10f8_4100;
  }
  else {
    if (cVar1 != '\x04') {
      return 0;
    }
    puVar3 = (undefined1 *)&DAT_10f8_3d81;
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


