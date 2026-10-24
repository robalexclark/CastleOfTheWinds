// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:28ba; signature and types are provisional.
// Calls: [FUN_1010_2b5e]
// Callers: [FUN_1010_201c]

undefined2 __cdecl16far FUN_1010_28ba(int param_1)

{
  uint uVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  undefined2 uVar5;
  uint local_6;
  
  if (((*(int *)(param_1 + 10) < 0x43) || (*(int *)(param_1 + 8) < 3)) ||
     (9 < *(int *)(param_1 + 8))) goto LAB_1010_298e;
  if ((*(int *)(param_1 + 8) < 4) || (8 < *(int *)(param_1 + 8))) {
    uVar1 = *(uint *)(param_1 + 10);
    if (((int)uVar1 < 0x57) || (*(int *)(param_1 + 8) != 3)) {
      local_6 = *(uint *)(*(int *)(param_1 + 8) * 2 + 0x9bc);
    }
    else {
      local_6 = *(int *)(*(int *)(param_1 + 8) * 2 + 0x9ba) + 7;
    }
    if ((uVar1 & 3) == 0) {
      local_6 = local_6 + 1;
    }
    uVar2 = (int)(uVar1 - 1) >> 2;
    iVar3 = FUN_1010_2b5e((long)(int)uVar1 * 0x16d +
                          CONCAT22(((int)(uVar1 - 1) >> 0xf) + ((int)local_6 >> 0xf) +
                                   (uint)CARRY2(uVar2,local_6),uVar2 + local_6) + 1,7,0);
    iVar4 = -(iVar3 - local_6);
    if (*(int *)(param_1 + 8) == 3) {
      if ((iVar4 < *(int *)(param_1 + 0xe)) ||
         ((-*(int *)(param_1 + 0xe) == iVar3 - local_6 && (1 < *(int *)(param_1 + 4)))))
      goto LAB_1010_2978;
    }
    else if ((*(int *)(param_1 + 0xe) < iVar4) ||
            ((iVar4 == *(int *)(param_1 + 0xe) && (*(int *)(param_1 + 4) < 1)))) goto LAB_1010_2978;
LAB_1010_298e:
    uVar5 = 0;
  }
  else {
LAB_1010_2978:
    uVar5 = 1;
  }
  return uVar5;
}


