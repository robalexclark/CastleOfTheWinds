// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:1f24; signature and types are provisional.
// Calls: [FUN_1058_29f8, FUN_1070_0000, FUN_1040_04fa, FUN_1040_031a]
// Callers: [FUN_1038_0c6c]

void __cdecl16far FUN_1038_1f24(void)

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
  uStack_4 = 0x10d8;
  local_6 = 0;
  local_8 = *(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98);
  local_a = FUN_1040_031a(local_8);
  local_a = local_a + DAT_10d8_00a2 * DAT_10d8_4d66;
  if (0 < local_a) {
    do {
      iVar4 = FUN_1040_04fa(1,&local_10,&local_e);
      if (iVar4 == 0) {
        return;
      }
      iVar4 = FUN_1058_29f8(0,0x18,0x412,0x10d8,local_8);
      if ((iVar4 == 0xb) && (DAT_10d8_0096 == 0x1b)) {
        iVar4 = 3;
      }
      iVar2 = (local_e * 0x40 + local_10) * 3;
      if (*(char *)(iVar2 + 0xcf4) == '\0') {
        uVar3 = FUN_1070_0000(&local_c);
        *(undefined1 *)(iVar2 + 0xcf4) = uVar3;
      }
      else {
        local_c = (int *)((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar2 + 0xcf4)];
      }
      if (local_c != (int *)0x0) {
        *(undefined2 *)(iVar2 + 0xcf2) =
             CONCAT11((char)((uint)*(undefined2 *)(iVar2 + 0xcf2) >> 8),0x22);
        *(byte *)(iVar2 + 0xcf3) = *(byte *)(iVar2 + 0xcf3) | 0x11;
        puVar1 = (uint *)(*local_c + 4);
        *puVar1 = *puVar1 ^ (byte)(*(byte *)(*local_c + 4) ^ (byte)iVar4) & 0x7f;
      }
      local_6 = local_6 + 1;
    } while (local_6 < local_a);
  }
  return;
}


