// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:368c; signature and types are provisional.
// Calls: [FUN_1070_2a26, FUN_1088_0000, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1048_00ca, FUN_1060_4d72, FUN_1058_11ae]
// Callers: [FUN_10a8_01e0]

void __cdecl16far FUN_10a8_368c(void)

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
  uStack_4 = 0x10f8;
  local_a = *(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88);
  if (*(int *)(DAT_10f8_0096 * 0x24 + 0x3d86) == 2) {
    local_8 = 1;
    do {
      FUN_1058_11ae(local_8,DAT_10f8_4d1d,DAT_10f8_4d1c,&local_10,&local_e);
      iVar2 = (local_e * 0x40 + local_10) * 3;
      pcVar4 = (char *)(iVar2 + 0xce2);
      if ((*(char *)(iVar2 + 0xce4) == '\0') && ((*pcVar4 == '\x01' || (*pcVar4 == '\x02')))) {
        local_6 = FUN_1070_2a26(0,0x18,0x50a,0x10f8,local_a);
        if ((local_6 == 0xb) && ((DAT_10f8_0096 == 6 || (DAT_10f8_0096 == 0x14)))) {
          local_6 = 3;
        }
        uVar1 = FUN_1088_0000(&local_c);
        *(undefined1 *)(iVar2 + 0xce4) = uVar1;
        if (local_c != 0) {
          if ((char)*(undefined2 *)pcVar4 == '\x01') {
            uVar1 = 0x22;
          }
          else {
            uVar1 = 0x3d;
          }
          uStack_91 = (undefined1)((uint)*(undefined2 *)pcVar4 >> 8);
          *(uint *)pcVar4 = CONCAT11(uStack_91,uVar1);
          *(byte *)(iVar2 + 0xce3) = *(byte *)(iVar2 + 0xce3) | 0x11;
          iVar2 = LOCALLOCK(0x1088,local_c);
          *(uint *)(iVar2 + 4) =
               *(uint *)(iVar2 + 4) ^ (*(byte *)(iVar2 + 4) ^ (byte)local_6) & 0x7f;
          LOCALUNLOCK(0x2cf0,local_c);
        }
      }
      local_8 = local_8 + 1;
    } while (local_8 < 9);
    uVar3 = 0x38a;
  }
  else {
    uVar3 = 0x403;
  }
  FUN_1060_4d72(0,0,0,0,uVar3,0x69,local_90);
  FUN_1048_00ca(1,local_90);
  return;
}


