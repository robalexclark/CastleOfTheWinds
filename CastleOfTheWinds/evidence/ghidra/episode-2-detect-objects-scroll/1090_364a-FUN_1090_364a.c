// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:364a; signature and types are provisional.
// Calls: [FUN_1040_11ac, FUN_1070_0000, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1030_00ca, FUN_1058_29f8, FUN_1048_4fd4]
// Callers: [FUN_1090_01e0]

void __cdecl16far FUN_1090_364a(void)

{
  undefined1 uVar1;
  int iVar2;
  undefined2 uVar3;
  int unaff_BP;
  char *pcVar4;
  undefined1 uStack_91;
  undefined1 local_90 [128];
  int local_10;
  int local_e;
  int local_c;
  undefined2 local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_a = *(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98);
  if (*(int *)(DAT_10d8_0096 * 0x24 + 0x3d96) == 2) {
    local_8 = 1;
    do {
      FUN_1040_11ac(local_8,DAT_10d8_4e23,DAT_10d8_4e22,&local_10,&local_e);
      iVar2 = (local_e * 0x40 + local_10) * 3;
      pcVar4 = (char *)(iVar2 + 0xcf2);
      if ((*(char *)(iVar2 + 0xcf4) == '\0') && ((*pcVar4 == '\x01' || (*pcVar4 == '\x02')))) {
        local_6 = FUN_1058_29f8(0,0x18,0x412,0x10d8,local_a);
        if ((local_6 == 0xb) && (DAT_10d8_0096 == 0x1b)) {
          local_6 = 3;
        }
        uVar1 = FUN_1070_0000(&local_c);
        *(undefined1 *)(iVar2 + 0xcf4) = uVar1;
        if (local_c != 0) {
          if ((char)*(undefined2 *)pcVar4 == '\x01') {
            uVar1 = 0x22;
          }
          else {
            uVar1 = 0x3d;
          }
          uStack_91 = (undefined1)((uint)*(undefined2 *)pcVar4 >> 8);
          *(uint *)pcVar4 = CONCAT11(uStack_91,uVar1);
          *(byte *)(iVar2 + 0xcf3) = *(byte *)(iVar2 + 0xcf3) | 0x11;
          iVar2 = LOCALLOCK(0x1070,local_c);
          *(uint *)(iVar2 + 4) =
               *(uint *)(iVar2 + 4) ^ (*(byte *)(iVar2 + 4) ^ (byte)local_6) & 0x7f;
          LOCALUNLOCK(0x32f0,local_c);
        }
      }
      local_8 = local_8 + 1;
    } while (local_8 < 9);
    uVar3 = 0x38a;
  }
  else {
    uVar3 = 0x403;
  }
  FUN_1048_4fd4(0,0,0,0,uVar3,0x69,local_90);
  FUN_1030_00ca(1,local_90);
  return;
}


