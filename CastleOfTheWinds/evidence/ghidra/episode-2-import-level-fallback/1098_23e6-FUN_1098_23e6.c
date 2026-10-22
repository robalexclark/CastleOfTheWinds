// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:23e6; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1098_23e6, FUN_1010_0c82, FUN_1098_2552, KERNEL::LOCALLOCK, FUN_1040_1f56]
// Callers: [FUN_1098_23e6, FUN_1098_1ffc]

undefined2 __stdcall16far FUN_1098_23e6(undefined2 param_1,int *param_2)

{
  int iVar1;
  undefined2 uVar2;
  uint uVar3;
  int unaff_BP;
  int iVar4;
  uint uVar5;
  undefined2 uVar6;
  int local_e;
  int iStack_c;
  uint local_a;
  undefined2 local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar4 = 0x2d;
  iStack_c = (int)((ulong)*(undefined4 *)param_2 >> 0x10);
  local_e = (int)*(undefined4 *)param_2;
  if (1 < *(uint *)(local_e + 0x24)) {
    iVar4 = (*(int *)(local_e + 0x24) + 8) * 5;
  }
  local_8 = FUN_1040_1f56(iVar4,0x42);
  iVar1 = LOCALLOCK(0x1040,local_8);
  uVar6 = 0x1010;
  FUN_1010_0c82(iVar1,0x10d8,local_e,iStack_c,iVar4);
  _local_e = CONCAT22(iStack_c,local_e + iVar4);
  *(undefined2 *)(iVar1 + 10) = param_1;
  if (*(int *)(iVar1 + 6) != 0) {
    uVar2 = FUN_1098_2552(&local_e);
    *(undefined2 *)(iVar1 + 6) = uVar2;
  }
  *(undefined2 *)(iVar1 + 0x26) = *(undefined2 *)(iVar1 + 0x24);
  uVar5 = iVar1 + 0x28;
  uVar3 = *(int *)(iVar1 + 0x24) * 5 + iVar1 + 0x28;
  if (uVar5 < uVar3) {
    do {
      local_a = uVar3;
      if (*(int *)(uVar5 + 3) != 0) {
        uVar2 = (undefined2)((ulong)_local_e >> 0x10);
        iVar4 = (int)_local_e;
        if ((*(byte *)(iVar4 + 9) & 0x80) == 0) {
          local_6 = 0x16;
          if (1 < (*(byte *)(iVar4 + 10) & 0xf)) {
            local_6 = (*(byte *)(iVar4 + 10) & 0xf) * 10 + 0xc;
          }
          uVar6 = FUN_1040_1f56(local_6,0x42);
          *(undefined2 *)(uVar5 + 3) = uVar6;
          iVar4 = LOCALLOCK(0x1040,uVar6);
          FUN_1010_0c82(iVar4,0x10d8,local_e,iStack_c,local_6);
          *(uint *)(iVar4 + 10) =
               *(uint *)(iVar4 + 10) ^
               (byte)((byte)(*(int *)(iVar4 + 10) << 4) ^ *(byte *)(iVar4 + 10)) & 0xf0;
          _local_e = CONCAT22(iStack_c,local_e + local_6);
          if (*(int *)(iVar4 + 6) != 0) {
            uVar6 = FUN_1098_2552(&local_e);
            *(undefined2 *)(iVar4 + 6) = uVar6;
          }
          uVar6 = 0x32f0;
          LOCALUNLOCK(0x1010,*(undefined2 *)(uVar5 + 3));
        }
        else {
          uVar2 = FUN_1098_23e6(local_8,&local_e);
          *(undefined2 *)(uVar5 + 3) = uVar2;
        }
      }
      uVar5 = uVar5 + 5;
      uVar3 = local_a;
    } while (uVar5 < local_a);
  }
  LOCALUNLOCK(uVar6,local_8);
  *param_2 = local_e;
  param_2[1] = iStack_c;
  return local_8;
}


