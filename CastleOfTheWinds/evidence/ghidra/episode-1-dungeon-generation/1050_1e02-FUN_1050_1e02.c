// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:1e02; signature and types are provisional.
// Calls: [FUN_1070_2a26, FUN_1088_0000, FUN_1058_04f4, FUN_1058_0314]
// Callers: [FUN_1050_0a3a]

void __cdecl16far FUN_1050_1e02(void)

{
  uint *puVar1;
  int iVar2;
  undefined1 uVar3;
  int iVar4;
  int unaff_BP;
  int local_10;
  int local_e;
  int *local_c;
  int local_a;
  undefined2 local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_6 = 0;
  local_8 = *(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88);
  local_a = FUN_1058_0314(local_8);
  local_a = local_a + DAT_10f8_00a2 * DAT_10f8_4c60;
  if (0 < local_a) {
    do {
      iVar4 = FUN_1058_04f4(1,&local_10,&local_e);
      if (iVar4 == 0) {
        return;
      }
      iVar4 = FUN_1070_2a26(0,0x18,0x50a,0x10f8,local_8);
      if ((iVar4 == 0xb) && ((DAT_10f8_0096 == 6 || (DAT_10f8_0096 == 0x14)))) {
        iVar4 = 3;
      }
      iVar2 = (local_e * 0x40 + local_10) * 3;
      if (*(char *)(iVar2 + 0xce4) == '\0') {
        uVar3 = FUN_1088_0000(&local_c);
        *(undefined1 *)(iVar2 + 0xce4) = uVar3;
      }
      else {
        local_c = (int *)((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar2 + 0xce4)];
      }
      if (local_c != (int *)0x0) {
        *(undefined2 *)(iVar2 + 0xce2) =
             CONCAT11((char)((uint)*(undefined2 *)(iVar2 + 0xce2) >> 8),0x22);
        *(byte *)(iVar2 + 0xce3) = *(byte *)(iVar2 + 0xce3) | 0x11;
        puVar1 = (uint *)(*local_c + 4);
        *puVar1 = *puVar1 ^ (byte)(*(byte *)(*local_c + 4) ^ (byte)iVar4) & 0x7f;
      }
      local_6 = local_6 + 1;
    } while (local_6 < local_a);
  }
  return;
}


